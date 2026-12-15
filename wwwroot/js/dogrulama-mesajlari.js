(() => {
    const mesajlar = {
        required: "Bu alan zorunludur.",
        remote: "Bu alana geçerli bir değer girin.",
        email: "Geçerli bir e-posta adresi girin.",
        url: "Geçerli bir web adresi girin.",
        date: "Geçerli bir tarih girin.",
        dateISO: "Geçerli bir tarih girin.",
        number: "Geçerli bir sayı girin.",
        digits: "Yalnızca rakam girin.",
        equalTo: "Aynı değeri tekrar girin.",
        maxlength: "En fazla {0} karakter girin.",
        minlength: "En az {0} karakter girin.",
        rangelength: "{0} ile {1} arasında karakter girin.",
        range: "{0} ile {1} arasında bir değer girin.",
        max: "En fazla {0} değerini girin.",
        min: "En az {0} değerini girin.",
        step: "{0} değerinin katı olan bir sayı girin."
    };

    if (window.jQuery?.validator) {
        Object.assign(window.jQuery.validator.messages, mesajlar);
    }

    // Tarayıcının yerel doğrulamasını kullanan formlarda mevcut kurallara Türkçe mesaj ver.
    const hataAtananAlanlar = new WeakSet();
    document.addEventListener("invalid", (olay) => {
        const alan = olay.target;
        const durum = alan.validity;
        if (!durum || durum.customError) return;

        let kural;
        let sinir;
        if (durum.badInput) kural = alan.type === "number" ? "number" : "date";
        else if (durum.valueMissing) kural = "required";
        else if (durum.typeMismatch) kural = alan.type === "email" ? "email" : "url";
        else if (durum.patternMismatch) kural = "regex";
        else if (durum.tooShort) { kural = "minlength"; sinir = alan.minLength; }
        else if (durum.tooLong) { kural = "maxlength"; sinir = alan.maxLength; }
        else if (durum.rangeUnderflow) { kural = "min"; sinir = alan.min; }
        else if (durum.rangeOverflow) { kural = "max"; sinir = alan.max; }
        else if (durum.stepMismatch) { kural = "step"; sinir = alan.step; }

        if (!kural) return;
        const mesaj = alan.getAttribute("data-msg-" + kural) || alan.getAttribute("data-val-" + kural)
            || (mesajlar[kural] || "Değeri istenen biçimde girin.").replace("{0}", sinir);
        alan.setCustomValidity(mesaj);
        hataAtananAlanlar.add(alan);
    }, true);

    function mesajiTemizle(alan) {
        if (hataAtananAlanlar.delete(alan)) {
            alan.setCustomValidity("");
        }
    }

    document.addEventListener("input", (olay) => mesajiTemizle(olay.target));
    document.addEventListener("change", (olay) => mesajiTemizle(olay.target));
    document.addEventListener("reset", (olay) => Array.from(olay.target.elements).forEach(mesajiTemizle));
})();
