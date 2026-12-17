// jQuery Validation, ondalık sayılarda varsayılan olarak nokta (150.50) bekler.
// Uygulamamız Türkçe çalıştığı için virgüllü sayıları (150,50) kabul edecek şekilde
// "number" ve "range" kontrollerini değiştiriyoruz.

$.validator.methods.number = function (value, element) {
    return this.optional(element) || /^-?\d+(,\d+)?$/.test(value);
};

$.validator.methods.range = function (value, element, param) {
    var sayi = parseFloat(value.replace(",", "."));
    return this.optional(element) || (sayi >= param[0] && sayi <= param[1]);
};

// Kütüphanenin hazır İngilizce mesajlarının Türkçesi.
// Modelde ErrorMessage yazılmamış kurallar için bunlar gösterilir.
$.extend($.validator.messages, {
    required: "Bu alan zorunludur.",
    email: "Geçerli bir e-posta adresi giriniz.",
    number: "Geçerli bir sayı giriniz.",
    digits: "Sadece rakam giriniz.",
    date: "Geçerli bir tarih giriniz.",
    equalTo: "İki alan aynı olmalıdır.",
    step: "Geçerli bir değer giriniz.",
    min: $.validator.format("En az {0} olmalıdır."),
    max: $.validator.format("En fazla {0} olmalıdır."),
    range: $.validator.format("{0} ile {1} arasında olmalıdır."),
    minlength: $.validator.format("En az {0} karakter giriniz."),
    maxlength: $.validator.format("En fazla {0} karakter giriniz.")
});
