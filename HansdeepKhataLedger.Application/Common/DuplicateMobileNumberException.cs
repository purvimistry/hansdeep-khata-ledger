using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace HansdeepKhataLedger.Application.Common
{
    public class DuplicateMobileNumberException : Exception
    {
        public DuplicateMobileNumberException()
           : base("A customer with this mobile number already exists.")
        {
        }
    }
}
