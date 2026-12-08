using Microsoft.AspNetCore.Identity;

namespace VeterinerKlinigi.Kimlik;

internal sealed class TurkceKimlikHatalari : IdentityErrorDescriber
{
    public override IdentityError InvalidEmail(string? email) =>
        Hata(nameof(InvalidEmail), "Geçerli bir e-posta adresi girin.");

    public override IdentityError InvalidUserName(string? userName) =>
        Hata(nameof(InvalidUserName), "E-posta adresi kullanıcı adı olarak kullanılamıyor.");

    public override IdentityError DuplicateEmail(string email) =>
        Hata(nameof(DuplicateEmail), "Bu e-posta adresi zaten kullanılıyor.");

    public override IdentityError DuplicateUserName(string userName) =>
        Hata(nameof(DuplicateUserName), "Bu e-posta adresi zaten kullanılıyor.");

    public override IdentityError PasswordTooShort(int length) =>
        Hata(nameof(PasswordTooShort), $"Parola en az {length} karakter olmalıdır.");

    public override IdentityError PasswordRequiresNonAlphanumeric() =>
        Hata(nameof(PasswordRequiresNonAlphanumeric), "Parola en az bir özel karakter içermelidir.");

    public override IdentityError PasswordRequiresDigit() =>
        Hata(nameof(PasswordRequiresDigit), "Parola en az bir rakam içermelidir.");

    public override IdentityError PasswordRequiresLower() =>
        Hata(nameof(PasswordRequiresLower), "Parola en az bir küçük harf içermelidir.");

    public override IdentityError PasswordRequiresUpper() =>
        Hata(nameof(PasswordRequiresUpper), "Parola en az bir büyük harf içermelidir.");

    private static IdentityError Hata(string kod, string mesaj) =>
        new() { Code = kod, Description = mesaj };
}
