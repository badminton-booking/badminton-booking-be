#!/usr/bin/env bash
# Kích hoạt deploy một commit lên Render rồi chờ tới khi Render báo kết quả.
# Thoát 0 khi deploy "live", thoát 1 trong mọi trường hợp còn lại.
#
# Biến môi trường:
#   RENDER_API_KEY      (bắt buộc) khóa API của Render
#   RENDER_SERVICE_ID   (bắt buộc) dạng srv-xxxxxxxx
#   COMMIT_SHA          (bắt buộc) commit cần deploy
#   TIMEOUT_SECONDS     (tùy chọn) tổng thời gian chờ, mặc định 1500 (25 phút)
#   POLL_SECONDS        (tùy chọn) khoảng cách giữa hai lần hỏi, mặc định 15
#   RENDER_API_URL      (tùy chọn) mặc định https://api.render.com/v1 (đổi để chạy thử với server giả)
set -euo pipefail
: '
- Câu lệnh phía trên có tác dụng dặn bash "cái gì sai là dừng liền, đừng chạy tiếp".
  Nó gồm có 3 cờ:
    
  + -e: (errors) lệnh nào lỗi thì dừng lại
  + -u: dùng biến nào chưa đặt thì báo lỗi (như gõ sai tên biến)
  + -o pipefail : những lệnh nối bằng |, khúc nào lỗi cũng tính là lỗi của khúc đó luôn
'

: "${RENDER_API_KEY:?thiếu RENDER_API_KEY}"
: "${RENDER_SERVICE_ID:?thiếu RENDER_SERVICE_ID}"
: "${COMMIT_SHA:?thiếu COMMIT_SHA}"
API="${RENDER_API_URL:-https://api.render.com/v1}"
TIMEOUT="${TIMEOUT_SECONDS:-1500}"
POLL="${POLL_SECONDS:-15}"


: '
- Đây là một hàm tên call, bọc sẵn lệnh curl để gọi API của Render
Trong đó nó làm 4 nhiệm vụ chính:
 
 + Gửi kèm khóa API trong header(Authorization), để render xác nhận danh tính
 + Lưu nội dung Render trả về vào file tạm BODY
 + In ra mã trạng thái HTTP (200, 201, 401, ...)
 + Gọi quá 30 giây mà chưa có phản hồi thì bỏ.
 '
call() {
  curl -sS -o "$BODY" -w '%{http_code}' --max-time 30 \
    -H "Authorization: Bearer ${RENDER_API_KEY}" \
    -H 'Accept: application/json' \
    "$@"
}

BODY="$(mktemp)"
trap 'rm -f "$BODY"' EXIT

: '
  Lệnh đầu:
  - Có tác dụng là tạo một file tạm trống và lưu đường dẫn của nó vào biến BODY
  
  Lệnh hai:
  - Khi script kết thúc, dù xanh hay đỏ, thì xóa file tạm đó đi

'

echo "Gửi lệnh deploy commit ${COMMIT_SHA:0:7} lên ${RENDER_SERVICE_ID}"
code="$(call -X POST -H 'Content-Type: application/json' \
  -d "$(jq -n --arg sha "$COMMIT_SHA" '{commitId: $sha, clearCache: "do_not_clear"}')" \
  "${API}/services/${RENDER_SERVICE_ID}/deploys")"

: '
  - dòng echo: in ra log câu "gửi lệnh deploy commit abcxyx lên srv-xxx", chỉ lấy vài ký tự đầu của mã commit cho ngắn gọn
  - Dòng sau gọi hàm call để gửi yêu cầu tạo deploy tới render bằng đường này 
      "{API}/services/{RENDER_SERVICE_ID}/deploys")" - có gắn API key của của mình
  - và kèm theo một gói JSON nói deploy theo commit này và đừng xóa cache
  - mã của HTTP Render trả về được lưu vào biến code
'

if [[ "$code" != "201" ]]; then
  echo "::error::Render không nhận lệnh deploy (HTTP ${code}): $(head -c 300 "$BODY")"
  exit 1 
fi

: '
  - Nếu mã code mà khác 201 (deploy không thành công) thì in ra màn hình 
      một dòng lỗi màu đỏ, kèm 300 ký tự đầu của Render response, 
      rồi dừng script với exit 1
'

deploy_id="$(jq -r '.id // empty' "$BODY")"
if [[ -z "$deploy_id" ]]; then
  echo "::error::Render trả 201 nhưng không có deploy id"
  exit 1
fi
echo "Deploy id: ${deploy_id}"
[[ -n "${GITHUB_OUTPUT:-}" ]] && echo "deploy_id=${deploy_id}" >> "$GITHUB_OUTPUT"

: '
  - Đọc mã số của deploy (id) từ response của Render, và lưu vào biến deploy_id
  - Nếu không có Id thì in ra error và dừng với exit 1
  
  - Còn xuống dưới thì có id của deploy
  - Ghi id ra GITHUB_OUTPUT để các bước sau trong workflow lấy dùng -> chỉ khi chạy trên Github 
'

deadline=$((SECONDS + TIMEOUT))
last=""
errors=0
: '
  - SECONDS: là số giây mà script chạy, bash tự đếm
  - cộng thêm TIMEOUT là ra mốc phải dừng
  
  - last: để nhớ trạng thái của lần hỏi trước
  
  - tạo biến đếm số lần bị lỗi liên tiếp
'
while ((SECONDS < deadline)); do
  code="$(call "${API}/services/${RENDER_SERVICE_ID}/deploys/${deploy_id}" || true)"
: '
  - SECONDS < deadline ?
  
  - nếu bé hơn chưa timeout thì 
    + gọi cái render đó với deploy id đó và lấy status lưu vào trong biến code
    + tại sao lại bọc || true, mục đích của hàm này là xem trạng thái của lần deploy với id vừa lấy được
    + nhưng lúc đầu ta config là set -e -> nên là nếu không có || true thì script sẽ bị dừng lại ngay lập tức
'

  if [[ "$code" != "200" ]]; then
    errors=$((errors + 1))
    echo "Hỏi trạng thái lỗi (HTTP ${code}), lần ${errors}/5"
    ((errors >= 5)) && { echo "::error::Không hỏi được trạng thái deploy"; exit 1; }
    sleep "$POLL"
    continue
  fi
: '
  - Trường hợp mà khác 200 tức là có lỗi gì đó xảy ra
  - Cộng lỗi lên 1 đơn vị - và cho phép hỏi lại /5 lần
  - Nếu số vẫn lỗi từ 5 làn đổ lên thì thoát csript với exit 1
  
  - Và mỗi lần hỏi lại thì có sleep POLL tức là nghĩ 15 giây rồi
    sau đó quay lên trên tiếp tục
'
  errors=0

  status="$(jq -r '.status' "$BODY")"
  if [[ "$status" != "$last" ]]; then
    echo "Trạng thái: ${status}"
    last="$status"
  fi
: '
  - xuống dưới này tức code đã 200 rồi, nên ta reset lỗi về 0
  
  - Mở file body tạm ra, lấy status mà render response gán vào lại biến status của mình
  - kiểm tra xem status hiện có khác với status lần trước không
      nếu có thì in ra trạng thái đó và gán trạng thái đó là biến vào trạng thái cuối  
'
  case "$status" in
    live)
      exit 0 ;;
    build_failed|update_failed|pre_deploy_failed|canceled|deactivated)
      echo "::error::Deploy kết thúc với trạng thái ${status}"
      exit 1 ;;
  esac
: '
  - giống với switch case nằm bên C#
  - nếu status là live thì thoát với exit 0
  
  - các trạng thái: build_failed|update_failed|pre_deploy_failed|canceled|deactivated
    in ra lỗi đỏ "Deploy kế thức với status đó" rồi thoát ra với exit 1
    
  - còn lại default thì xuống sleep tức là ngủ 15s, rồi sau đó quay lại trên white check điều kiện
'
  sleep "$POLL"
done
: '
  - Trường hợp không vô white nữa thì xuống đây, in ra lỗi và thoát với exist là 1
'
echo "::error::Quá ${TIMEOUT} giây mà deploy chưa xong (trạng thái cuối: ${last:-không rõ})"
exit 1

