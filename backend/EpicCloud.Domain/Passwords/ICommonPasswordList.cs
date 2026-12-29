using System.Reflection;
using EpicCloud.Framework.Exceptions;

namespace EpicCloud.Domain.Passwords;

public interface ICommonPasswordList
{
    bool Contains(string password);
}
