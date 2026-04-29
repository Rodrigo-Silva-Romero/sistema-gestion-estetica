using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Domain.Dto
{
    public class LoginDto
    {
        public string Email { get; set; }
        public string Password { get; set; }

        public LoginDto()
        {
            Email = string.Empty;
            Password = string.Empty;
        }

        public LoginDto(String email, String password)
        {
            Email = email;
            Password = password;
        }
    }
}
