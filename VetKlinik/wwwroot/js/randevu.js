// Randevu formu: hizmet ve tarih seçilince boş saatleri REST API'den getirir.
// Kullanıcı bir saate tıklayınca hekim ve başlangıç zamanı gizli alanlara yazılır.

$(function () {
    var $form = $("#randevuFormu");
    var $saatler = $("#saatler");
    var $veterinerId = $("#VeterinerId");
    var $baslangic = $("#Baslangic");

    // Düzenleme sayfasında dolu gelir, yeni randevuda boştur.
    var haricRandevuId = $form.data("haric-randevu");

    function mesajGoster(metin) {
        $saatler.empty().append($("<span>").addClass("text-muted").text(metin));
    }

    function saatleriGetir() {
        var hizmetId = $("#HizmetId").val();
        var tarih = $("#Tarih").val();

        if (!hizmetId || !tarih) {
            mesajGoster("Hizmet ve tarih seçince boş saatler burada listelenir.");
            return;
        }

        mesajGoster("Boş saatler yükleniyor...");

        $.getJSON("/api/uygun-saatler", { hizmetId: hizmetId, tarih: tarih, haricRandevuId: haricRandevuId })
            .done(function (saatler) {
                if (saatler.length === 0) {
                    mesajGoster("Bu tarihte uygun saat yok. Başka bir gün deneyin.");
                    return;
                }

                $saatler.empty();
                $.each(saatler, function (i, saat) {
                    // "2026-12-21T09:00:00" -> "09:00"
                    var metin = saat.baslangic.substring(11, 16) + " " + saat.veterinerAdi;
                    var seciliMi = saat.baslangic === $baslangic.val()
                        && String(saat.veterinerId) === $veterinerId.val();

                    $("<button>")
                        .attr("type", "button")
                        .addClass("btn btn-sm saat-butonu")
                        .addClass(seciliMi ? "btn-primary" : "btn-outline-primary")
                        .text(metin)
                        .data("veterinerId", saat.veterinerId)
                        .data("baslangic", saat.baslangic)
                        .appendTo($saatler);
                });
            })
            .fail(function () {
                mesajGoster("Boş saatler getirilemedi. Lütfen tekrar deneyin.");
            });
    }

    // Saate tıklanınca seçimi gizli alanlara yaz ve düğmeyi renklendir.
    $saatler.on("click", ".saat-butonu", function () {
        $("#saatUyarisi").remove();
        $(".saat-butonu").removeClass("btn-primary").addClass("btn-outline-primary");
        $(this).removeClass("btn-outline-primary").addClass("btn-primary");

        $veterinerId.val($(this).data("veterinerId"));
        $baslangic.val($(this).data("baslangic"));
    });

    // Hizmet veya tarih değişince önceki seçim geçersiz olur.
    $("#HizmetId, #Tarih").on("change", function () {
        $veterinerId.val("");
        $baslangic.val("");
        saatleriGetir();
    });

    // Saat seçmeden gönderilirse uyar.
    $form.on("submit", function (e) {
        if (!$baslangic.val() && $("#HizmetId").val() && $("#Tarih").val()) {
            e.preventDefault();
            uyariGoster();
        }
    });

    function uyariGoster() {
        $("#saatUyarisi").remove();
        $("<div>").attr("id", "saatUyarisi").addClass("text-danger w-100")
            .text("Boş saatlerden birini seçiniz.").prependTo($saatler);
    }

    // Sayfa dolu açıldıysa (düzenleme veya hatalı form) saatleri hemen getir.
    saatleriGetir();
});
