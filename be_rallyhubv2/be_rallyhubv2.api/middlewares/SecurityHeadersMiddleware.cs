namespace be_rallyhubv2.middlewares;

public sealed class SecurityHeadersMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context)
    {
        context.Response.OnStarting(() =>
        {
            var headers = context.Response.Headers;
            headers["X-Content-Type-Options"] = "nosniff";
            headers["X-Frame-Options"] = "DENY";
            headers["Referrer-Policy"] = "no-referrer";
            return Task.CompletedTask;
        });
        
        return next(context);
    }
}
/*
 * - Phía trên là 3 header dặn trình duyệt cư xử an toàn hơn khi nhận response từ API
 * 1. X-Content-Type-Options: nosniff:  tin đúng content-type mà tôi đâ ghi, đừng tự đoán loại file
 *      chặn: kẻ xấu upload file ghi là ảnh nhwung bên trong là JS. Trình duyệt tự đoán theo nội thì thì có thể chạy script đó
 *
 * 2. X-Frame-Options: DENY: kông trang nào được nhúng tôi vào <iframe>
 *      không cho một trang ảo nào mà đè một cái button của mình "clickjacking"
 *
 * 3. Referrer-Policy: no-referrer: từ resposne này đi sang chỗ khác thì đừng nói mình đến từ đâu
 *      bình thường trình duyệt gửi URL trang trước trong header Referer. Nếu URL có dữ liệu nhạy cảm, ví
 *      /reset-password?token=abc123, trang bên ngoài sẽ nhận được token
 *
 */