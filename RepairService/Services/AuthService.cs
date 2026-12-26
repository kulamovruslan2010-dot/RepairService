using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using RepairService.Models;

namespace RepairService.Services;

/// <summary>Аутентификация по логину и паролю (SHA-256, без «соли» — учебный проект).</summary>
public class AuthService
{
    public static string Hash(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }

    /// <summary>Возвращает пользователя при успешном входе, иначе null.</summary>
    public User? Login(string login, string password)
    {
        using var db = new Db();
        var hash = Hash(password);
        return db.Users
            .Include(u => u.Client)
            .Include(u => u.Master)
            .FirstOrDefault(u => u.Login == login && u.PasswordHash == hash);
    }
}
