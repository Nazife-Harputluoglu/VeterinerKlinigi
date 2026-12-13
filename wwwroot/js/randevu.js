$(function () {
    const form = $("#randevu-formu");
    if (!form.length) return;

    const hayvan = $("#EvcilHayvanId");
    const hizmet = $("#HizmetId");
    const veteriner = $("#VeterinerId");
    const tarih = $("#Tarih");
    const saat = $("#BaslangicDakika");
    const saatler = $("#randevu-saatleri");
    const mesaj = $("#randevu-uygunluk");
    const kaydet = $("#randevu-kaydet");
    const varsayilanSaat = form.attr("data-saat");
    const apiKullan = form.attr("data-api") === "true";
    let veterinerIstegi;
    let saatIstegi;
    let veterinerSorguNo = 0;
    let saatSorguNo = 0;
    let tarife;
    let gonderiliyor = false;

    function sifirla(secim, metin) {
        secim.empty().append(new Option(metin, ""));
    }

    function ozetiGuncelle() {
        const tamam = Boolean(hayvan.val() && hizmet.val() && veteriner.val() && tarih.val() && saat.val());
        const seciliHizmet = hizmet.find(":selected");
        const sure = tarife ? tarife.sureDakika : seciliHizmet.attr("data-sure");
        const ucret = tarife ? tarife.ucret : seciliHizmet.attr("data-ucret");
        $("#randevu-ozeti").prop("hidden", !sure);
        $("#randevu-tarife").text(sure ? sure + " dakika · " + ucret : "");
        $("#randevu-secim").text(tamam ? [hayvan, hizmet, veteriner].map(x => x.find(":selected").text())
            .concat(tarih.val().split("-").reverse().join("."), saat.find(":selected").text()).join(" · ") : "");
        saatler.children().each(function () {
            $(this).attr("aria-pressed", String(this.value === saat.val()));
        });
        kaydet.prop("disabled", !tamam || gonderiliyor);
    }

    function hatayiGoster(istek, durum, varsayilan) {
        if (durum === "abort") return;
        const metinler = {
            401: "Oturumunuz sona erdi. Yeniden giriş yapın.",
            403: "Bu sorguyu yapma yetkiniz yok.",
            404: "Seçilen kayıt bulunamadı veya erişilemiyor."
        };
        mesaj.text(metinler[istek.status] ||
            (istek.status === 400 ? istek.responseJSON?.detail : null) || varsayilan);
    }

    function saatleriGetir(secili) {
        const sorguNo = ++saatSorguNo;
        if (saatIstegi) saatIstegi.abort();
        sifirla(saat, "Uygun saat seçin");
        saatler.empty().prop("hidden", true);
        tarife = null;
        mesaj.text("");
        ozetiGuncelle();
        if (!hayvan.val() || !hizmet.val() || !veteriner.val() || !tarih.val()) return;

        mesaj.text("Uygun saatler yükleniyor…");
        const sorgu = { hizmetId: hizmet.val(), veterinerId: veteriner.val(), tarih: tarih.val() };
        if (apiKullan) {
            sorgu.hayvanId = hayvan.val();
        } else {
            sorgu.evcilHayvanId = hayvan.val();
            sorgu.randevuId = form.attr("data-kayit") || "";
        }
        saatIstegi = $.getJSON(form.attr("data-saat-url"), sorgu).done(function (sonuc) {
            if (sorguNo !== saatSorguNo) return;
            const araliklar = apiKullan ? sonuc : sonuc.saatler;
            tarife = !apiKullan && sonuc.sureDakika > 0 ? sonuc : null;
            araliklar.forEach(aralik => {
                saat.append(new Option(aralik.saat, aralik.dakika));
                $("<button>", {
                    type: "button",
                    class: "btn btn-outline-primary randevu-saat",
                    value: aralik.dakika,
                    text: aralik.saat
                }).appendTo(saatler);
            });
            saatler.prop("hidden", !araliklar.length);
            if (secili != null) saat.val(secili);
            mesaj.text(apiKullan
                ? (araliklar.length ? "" : "Bu tarih için uygun saat bulunamadı. Başka bir tarih veya veteriner seçin.")
                : sonuc.mesaj || "");
            ozetiGuncelle();
        }).fail(function (istek, durum) {
            if (sorguNo !== saatSorguNo) return;
            hatayiGoster(istek, durum, "Uygun saatler alınamadı. Lütfen tekrar deneyin.");
        });
    }

    function veterinerleriGetir(seciliVeteriner, seciliSaat) {
        const sorguNo = ++veterinerSorguNo;
        if (veterinerIstegi) veterinerIstegi.abort();
        sifirla(veteriner, hizmet.val() ? "Veteriner seçin" : "Önce hizmet seçin");
        saatleriGetir();
        if (!hizmet.val()) return;

        mesaj.text("Veterinerler yükleniyor…");
        veterinerIstegi = $.getJSON(form.attr("data-veteriner-url"), { hizmetId: hizmet.val() })
            .done(function (kayitlar) {
                if (sorguNo !== veterinerSorguNo) return;
                kayitlar.forEach(kayit => veteriner.append(new Option(kayit.ad, kayit.id)));
                if (seciliVeteriner != null) veteriner.val(seciliVeteriner);
                saatleriGetir(seciliSaat);
                if (!kayitlar.length) mesaj.text("Bu hizmeti verebilen aktif veteriner bulunamadı.");
            }).fail(function (istek, durum) {
                if (sorguNo !== veterinerSorguNo) return;
                hatayiGoster(istek, durum, "Veterinerler alınamadı. Lütfen tekrar deneyin.");
            });
    }

    hizmet.on("change", () => veterinerleriGetir());
    hayvan.add(veteriner).add(tarih).on("change", () => saatleriGetir());
    saat.on("change", ozetiGuncelle);
    saatler.on("click", "button", function () {
        saat.val(this.value).trigger("change");
    });
    form.on("submit", function (event) {
        if (gonderiliyor) {
            event.preventDefault();
            return;
        }
        if (event.isDefaultPrevented() || (typeof form.valid === "function" && !form.valid())) return;
        gonderiliyor = true;
        kaydet.prop("disabled", true).text("Kaydediliyor…");
    });
    $(window).on("pageshow", function (event) {
        if (!event.originalEvent?.persisted) return;
        gonderiliyor = false;
        kaydet.text("Randevuyu Kaydet");
        ozetiGuncelle();
    });
    veterinerleriGetir(form.attr("data-veteriner"), varsayilanSaat);
});
