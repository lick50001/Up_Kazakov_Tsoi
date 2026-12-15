using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace AttendanceDesktop.Models
{
    public class LoginRequest
    {
        public string Login { get; set; }
        public string Password { get; set; }
    }

    public class LoginResponse
    {
        public int Id { get; set; }
        public string FullName { get; set; }
        public string Token { get; set; }
    }

    public class QrGenerateRequest
    {
        public string Group { get; set; }
        public int Pair { get; set; }
    }

    public class QrGenerateResponse
    {
        public string Token { get; set; }
    }

    public class AttendanceRow
    {
        public int StudentId { get; set; }
        public string FullName{ get; set; }
        public string Status{ get; set; }
        public string Time{ get; set; }
    }
}
