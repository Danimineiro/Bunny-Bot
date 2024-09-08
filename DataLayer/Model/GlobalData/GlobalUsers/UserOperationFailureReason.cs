using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DataLayer.Model.GlobalData.GlobalUsers;

public enum UserOperationFailureReason
{
    NoFailure = 0,
    UserNotFound = 1,
    EmojiNotFound = 2,
    EmojiAlreadyPresent = 3
}
