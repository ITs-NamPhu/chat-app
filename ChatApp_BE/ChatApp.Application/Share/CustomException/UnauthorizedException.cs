namespace ChatApp.Application.Share.CustomException
{
    public class UnauthorizedException : Exception
    {
        public UnauthorizedException(string message = "Tên đăng nhập hoặc mật khẩu không chính xác.")
         : base(message)
        {
        }
    }
}