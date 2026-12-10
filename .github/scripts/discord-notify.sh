#!/usr/bin/env bash
# Gửi một tin tóm tắt kết quả CI/CD vào Discord.
# Không bao giờ làm hỏng workflow: lỗi gửi tin chỉ in cảnh báo.
#
# Biến môi trường:
#   DISCORD_WEBHOOK_URL  (rỗng thì bỏ qua)
#   STATUS               success | failure | cancelled
#   ENV_NAME             dev | prod
#   REPO, BRANCH, SHA, ACTOR, COMMIT_MESSAGE, RUN_URL, APP_URL
#   CI_RESULT, MIGRATE_RESULT, DEPLOY_RESULT, SMOKE_RESULT   (success | failure | skipped | cancelled)
set -uo pipefail


if [[ -z "${DISCORD_WEBHOOK_URL:-}" ]]; then
  echo "DISCORD_WEBHOOK_URL trống: bỏ qua thông báo Discord."
  exit 0
fi

case "${STATUS:-failure}" in
  success)   color=3066993;  title="✅ Deploy ${ENV_NAME:-?} thành công" ;;
  cancelled) color=9807270;  title="⚪ Deploy ${ENV_NAME:-?} bị hủy" ;;
  *)         color=15158332; title="❌ Deploy ${ENV_NAME:-?} thất bại" ;;
esac

subject="$(printf '%s' "${COMMIT_MESSAGE:-}" | head -n 1 | cut -c1-200)"
: '
  - Lấy dòng đầu của COMMIT_MESSAGE cắt ngắn tối đa 200 ký tự,
      nếu biến chưa đặt thì coi là rỗng.     
  - prinf %s: tức là in nguyên văn không thay đổi nội dung gì 
  - head -n 1: chỉ giữ dòng đầu. Commit message hay có nhiều dòng, dòng đầu là tiêu đề.
  - cut -c1-200: nếu tiêu đề dài hơn 200 ký tự thì cắt bớt 
'

: '
- dòng dầu có nghĩa là: dựng nội dung gửi cho discord vào biến payload, jp: công cụ xử lý json, -n: new (tự dụng)
- công thức chung: --arg tên "giá trị" -> đưa giá trị từ bash vào jp thành biến tên
- đưa giá trị title vào jp thành biến title
- đưa giá trị color vào jp thành biến color, argjson: tức giữ nguyên số
- đưa giá trị repo vào jp thành biến repo, chưa đặt biến repo thì để trống :-
- đưa mẫ commit đầu đủ vào jp thành biến sha
- đưa tên người kích hoạt(người push) vào jp thành biến actor
- đưa đường link tới lượt chạy trên GitHuc vào jb thành biến runUrl để bấm vào xem log
- đưa địa chỉ app trên Render vào jp thành biến appUrl
- đưa kết quả của bước CI (thành công, thất bại hay hủy) vào jp thành biến ci
- đua kết quả của bước migrate vào jp thành biến migrate
- đưa kết quả của bước deploy vòa jp thành biến deploy 
- đưa kết quả bước sau kiểm tra sau deploy (smoke test gọi thử /heath/live) vào jp thành biến smoke
- lấy giờ hiện tại đưa vào jp thành biến date

 allowed_mentions: {parse: []},
 -> dặn discord đừng có tag ai cả, phiền lắm

'


payload="$(jq -n \
  --arg title "$title" \
  --argjson color "$color" \
  --arg repo "${REPO:-}" \
  --arg branch "${BRANCH:-}" \
  --arg sha "${SHA:-}" \
  --arg actor "${ACTOR:-}" \
  --arg subject "$subject" \
  --arg runUrl "${RUN_URL:-}" \
  --arg appUrl "${APP_URL:-}" \
  --arg ci "${CI_RESULT:-skipped}" \
  --arg migrate "${MIGRATE_RESULT:-skipped}" \
  --arg deploy "${DEPLOY_RESULT:-skipped}" \
  --arg smoke "${SMOKE_RESULT:-skipped}" \
  --arg now "$(date -u +%Y-%m-%dT%H:%M:%SZ)" \
  '{
    allowed_mentions: {parse: []},
    embeds: [{
      title: $title,
      description: (if $subject == "" then null else $subject end),
      url: (if $runUrl == "" then null else $runUrl end),
      color: $color,
      fields: ([
        {name: "Repo",   value: $repo,   inline: true},
        {name: "Nhánh",  value: $branch, inline: true},
        {name: "Commit", value: ($sha[0:7]), inline: true},
        {name: "Người kích hoạt", value: $actor, inline: true},
        {name: "Các bước", value: ("CI: " + $ci + "\nMigration: " + $migrate + "\nDeploy: " + $deploy + "\nKiểm tra sau deploy: " + $smoke), inline: false}
      ] + (if $appUrl == "" then [] else [{name: "Địa chỉ", value: $appUrl, inline: false}] end)),
      timestamp: $now
    }]
  } | .embeds[0] |= with_entries(select(.value != null))')" || { echo "::warning::Không dựng được nội dung Discord"; exit 0; }
: '
-  .embeds[0] |= with_entries(select(.value != null
-> có tác dụng là check qua cái embeds phia trên, nối hết tất cả các trường khác null lại (tức null thì bỏ qua)

-  echo "::warning::Không dựng được nội dung Discord"; exit 0;
-> nếu jp mà ko dựng được json thì quăng lỗi exit 0
'


http="$(curl -sS -o /dev/null -w '%{http_code}' --max-time 20 \
  -H 'Content-Type: application/json' --data-binary "$payload" "$DISCORD_WEBHOOK_URL")" || http="lỗi mạng"

: '
- sS: chạy im lặng, nhưng nếu lỗi vẫn hiện thông báo lỗi
-o /dev/null: vứt nội dung Discord trả lời đi, vì chỉ cần  mã HTTP.
- -w ''{http_code}'': in ra mã HTTP    
- --max-time 20: chờ tối đa 20s
- và gửi cái playload kie đến url webhook của tôi, ko gửi được thì gắn http = lỗi mạng(curl failed)
'

# Discord trả 204 khi gửi được
if [[ "$http" != "204" && "$http" != "200" ]]; then
  echo "::warning::Gửi Discord không thành công (HTTP ${http})"
fi
: '
Nếu http khác 204 (ko tạo thành công) hoặc khác 200 ko ok thì quăng lỗi và thoát
'
exit 0

