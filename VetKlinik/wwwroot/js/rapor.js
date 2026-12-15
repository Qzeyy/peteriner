// Admin paneli: hizmet raporunu REST API'den getirip tabloya yazar.

$(function () {
    var $govde = $("#raporGovdesi");

    function mesajGoster(metin) {
        $govde.empty().append(
            $("<tr>").append($("<td>").attr("colspan", 4).addClass("text-muted").text(metin)));
    }

    $.getJSON("/api/raporlar/hizmetler")
        .done(function (rapor) {
            if (rapor.length === 0) {
                mesajGoster("Henüz randevu yok.");
                return;
            }

            $govde.empty();
            $.each(rapor, function (i, satir) {
                var gelir = satir.gelir.toLocaleString("tr-TR", { minimumFractionDigits: 2 }) + " ₺";

                $("<tr>")
                    .append($("<td>").text(satir.hizmetAdi))
                    .append($("<td>").addClass("text-end").text(satir.randevuSayisi))
                    .append($("<td>").addClass("text-end").text(satir.tamamlananSayisi))
                    .append($("<td>").addClass("text-end").text(gelir))
                    .appendTo($govde);
            });
        })
        .fail(function () {
            mesajGoster("Rapor getirilemedi.");
        });
});
