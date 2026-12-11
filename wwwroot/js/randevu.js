$(function () {
    const form = $("#randevu-formu");
    if (!form.length) return;

    const hayvan = $("#EvcilHayvanId");
    const hizmet = $("#HizmetId");
    const veteriner = $("#VeterinerId");
    const tarih = $("#Tarih");
    const saat = $("#BaslangicDakika");
    const mesaj = $("#randevu-uygunluk");
    const kaydet = $("#randevu-kaydet");
    const varsayilanSaat = form.attr("data-saat");
    let veterinerIstegi;
    let saatIstegi;
    let tarife;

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
        kaydet.prop("disabled", !tamam);
    }

    function saatleriGetir(secili) {
        if (saatIstegi) saatIstegi.abort();
        sifirla(saat, "Uygun saat seçin");
        tarife = null;
        mesaj.text("");
        ozetiGuncelle();
        if (!hayvan.val() || !hizmet.val() || !veteriner.val() || !tarih.val()) return;

        mesaj.text("Uygun saatler yükleniyor…");
        saatIstegi = $.getJSON(form.attr("data-saat-url"), {
            evcilHayvanId: hayvan.val(), hizmetId: hizmet.val(), veterinerId: veteriner.val(),
            tarih: tarih.val(), randevuId: form.attr("data-kayit") || ""
        }).done(function (sonuc) {
            tarife = sonuc.sureDakika > 0 ? sonuc : null;
            sonuc.saatler.forEach(aralik => saat.append(new Option(aralik.saat, aralik.dakika)));
            if (secili != null) saat.val(secili);
            mesaj.text(sonuc.mesaj || "");
            ozetiGuncelle();
        }).fail(function (_, durum) {
            if (durum !== "abort") mesaj.text("Uygun saatler alınamadı. Lütfen tekrar deneyin.");
        });
    }

    function veterinerleriGetir(seciliVeteriner, seciliSaat) {
        if (veterinerIstegi) veterinerIstegi.abort();
        sifirla(veteriner, hizmet.val() ? "Veteriner seçin" : "Önce hizmet seçin");
        saatleriGetir();
        if (!hizmet.val()) return;

        veterinerIstegi = $.getJSON(form.attr("data-veteriner-url"), { hizmetId: hizmet.val() })
            .done(function (kayitlar) {
                kayitlar.forEach(kayit => veteriner.append(new Option(kayit.ad, kayit.id)));
                if (seciliVeteriner != null) veteriner.val(seciliVeteriner);
                saatleriGetir(seciliSaat);
                if (!kayitlar.length) mesaj.text("Bu hizmeti verebilen aktif veteriner bulunamadı.");
            }).fail(function (_, durum) {
                if (durum !== "abort") mesaj.text("Veterinerler alınamadı. Lütfen tekrar deneyin.");
            });
    }

    hizmet.on("change", () => veterinerleriGetir());
    hayvan.add(veteriner).add(tarih).on("change", () => saatleriGetir());
    saat.on("change", ozetiGuncelle);
    veterinerleriGetir(form.attr("data-veteriner"), varsayilanSaat);
});
