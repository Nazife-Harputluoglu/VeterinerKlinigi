using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace VeterinerKlinigi.Kimlik;

internal sealed class TurkceDogrulamaMesajlari : IValidationMetadataProvider
{
    internal static void Yapilandir(MvcOptions secenekler)
    {
        var mesaj = secenekler.ModelBindingMessageProvider;
        mesaj.SetMissingBindRequiredValueAccessor(alan => $"{alan} alanı zorunludur.");
        mesaj.SetMissingKeyOrValueAccessor(() => "Bir anahtar veya değer eksik.");
        mesaj.SetMissingRequestBodyRequiredValueAccessor(() => "İstek gövdesi zorunludur.");
        mesaj.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
        mesaj.SetAttemptedValueIsInvalidAccessor((_, alan) => $"{alan} alanına geçerli bir değer girin.");
        mesaj.SetNonPropertyAttemptedValueIsInvalidAccessor(_ => "Geçerli bir değer girin.");
        mesaj.SetUnknownValueIsInvalidAccessor(alan => $"{alan} alanına geçerli bir değer girin.");
        mesaj.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Geçerli bir değer girin.");
        mesaj.SetValueIsInvalidAccessor(_ => "Geçerli bir değer girin.");
        mesaj.SetValueMustBeANumberAccessor(alan => $"{alan} alanına geçerli bir sayı girin.");
        mesaj.SetNonPropertyValueMustBeANumberAccessor(() => "Geçerli bir sayı girin.");
        secenekler.ModelMetadataDetailsProviders.Add(new TurkceDogrulamaMesajlari());
        secenekler.Filters.Add<KimlikFormMesajlari>();
    }

    public void CreateValidationMetadata(ValidationMetadataProviderContext baglam)
    {
        var varsayilanKimlikArayuzu = baglam.Key.ContainerType?.Assembly.GetName().Name == "Microsoft.AspNetCore.Identity.UI";
        foreach (var kural in baglam.Attributes.OfType<ValidationAttribute>())
        {
            if (kural.ErrorMessageResourceName is not null || (!varsayilanKimlikArayuzu && kural.ErrorMessage is not null))
            {
                continue;
            }

            // Razor Pages ve MVC aynı özniteliklerden istemci mesajlarını da üretir.
            kural.ErrorMessage = kural switch
            {
                RequiredAttribute => "Bu alan zorunludur.",
                RangeAttribute => "{1} ile {2} arasında bir değer girin.",
                StringLengthAttribute uzunluk when uzunluk.MinimumLength > 0 => "{2} ile {1} arasında karakter girin.",
                StringLengthAttribute or MaxLengthAttribute => "En fazla {1} karakter girin.",
                MinLengthAttribute => "En az {1} karakter girin.",
                EmailAddressAttribute => "Geçerli bir e-posta adresi girin.",
                PhoneAttribute => "Geçerli bir telefon numarası girin.",
                UrlAttribute => "Geçerli bir web adresi girin.",
                CompareAttribute => "Girilen değerler eşleşmiyor.",
                RegularExpressionAttribute => "Değeri istenen biçimde girin.",
                _ => kural.ErrorMessage
            };
        }
    }
}

internal sealed class KimlikFormMesajlari : IPageFilter
{
    public void OnPageHandlerSelected(PageHandlerSelectedContext baglam) { }

    public void OnPageHandlerExecuting(PageHandlerExecutingContext baglam) { }

    public void OnPageHandlerExecuted(PageHandlerExecutedContext baglam)
    {
        if (baglam.HandlerInstance.GetType().Assembly.GetName().Name != "Microsoft.AspNetCore.Identity.UI")
        {
            return;
        }

        foreach (var girdi in baglam.ModelState.Values)
        {
            for (var i = 0; i < girdi.Errors.Count; i++)
            {
                var mesaj = girdi.Errors[i].ErrorMessage switch
                {
                    "Incorrect password." => "Parola doğru değil.",
                    "Verification code is invalid." or "Invalid authenticator code." => "Doğrulama kodu geçersiz.",
                    "Invalid login attempt." => "Giriş yapılamadı. Bilgilerinizi kontrol edip tekrar deneyin.",
                    "Invalid recovery code entered." => "Kurtarma kodu geçersiz veya daha önce kullanılmış.",
                    _ => null
                };

                if (mesaj is not null)
                {
                    girdi.Errors[i] = new ModelError(mesaj);
                }
            }
        }
    }
}
