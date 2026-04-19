using Lavka_Matie.Data;

namespace Lavka_Matie.Auth;

/// <summary>Текущий авторизованный пользователь (без MVVM — статическая сессия).</summary>
public static class Session
{
    public static User? currentUser { get; set; }
}
