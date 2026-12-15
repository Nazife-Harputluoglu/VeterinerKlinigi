document.querySelectorAll("input[data-saat-girdisi]").forEach((alan) => {
    alan.addEventListener("beforeinput", (olay) => {
        const konum = alan.selectionStart;
        if (konum !== alan.selectionEnd || alan.value[2] !== ":") return;

        // Ayırıcıya denk gelindiğinde silme işlemi komşu rakama uygulansın.
        if (olay.inputType === "deleteContentBackward" && konum === 3) {
            alan.setSelectionRange(2, 2);
        } else if (olay.inputType === "deleteContentForward" && konum === 2) {
            alan.setSelectionRange(3, 3);
        }
    });

    alan.addEventListener("input", (olay) => {
        if (olay.isComposing) return;
        const deger = alan.value;
        const rakamlar = deger.replace(":", "");
        if (!/^[0-9]{0,4}$/.test(rakamlar)) return;

        const bicimli = rakamlar.length >= 2
            ? rakamlar.slice(0, 2) + ":" + rakamlar.slice(2)
            : rakamlar;
        if (deger === bicimli) return;

        const rakamKonumu = deger.slice(0, alan.selectionStart).replace(":", "").length;
        const yeniKonum = rakamKonumu >= 2 && rakamlar.length >= 2 ? rakamKonumu + 1 : rakamKonumu;
        alan.value = bicimli;
        alan.setSelectionRange(yeniKonum, yeniKonum);
    });
});
