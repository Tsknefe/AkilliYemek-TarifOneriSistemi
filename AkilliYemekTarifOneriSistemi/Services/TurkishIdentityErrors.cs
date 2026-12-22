using Microsoft.AspNetCore.Identity;

namespace AkilliYemekTarifOneriSistemi.Services
{
    public class TurkishIdentityErrors : IdentityErrorDescriber
    {
        private static IdentityError Error(string code, string text) => new() { Code = code, Description = text };

        public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateUserName), "Bu e-posta ile zaten bir hesap var.");
        public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail), "Bu e-posta ile zaten bir hesap var.");
        public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), "Geçerli bir e-posta gir.");
        public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidUserName), "Geçerli bir e-posta gir.");
        public override IdentityError PasswordMismatch() => Error(nameof(PasswordMismatch), "Şu anki şifre hatalı.");
        public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), $"Şifre en az {length} karakter olmalı.");
        public override IdentityError PasswordRequiresDigit() => Error(nameof(PasswordRequiresDigit), "Şifrede en az bir rakam olmalı.");
        public override IdentityError PasswordRequiresLower() => Error(nameof(PasswordRequiresLower), "Şifrede en az bir küçük harf olmalı.");
        public override IdentityError PasswordRequiresUpper() => Error(nameof(PasswordRequiresUpper), "Şifrede en az bir büyük harf olmalı.");
        public override IdentityError PasswordRequiresNonAlphanumeric() => Error(nameof(PasswordRequiresNonAlphanumeric), "Şifrede en az bir özel karakter olmalı.");
    }
}
