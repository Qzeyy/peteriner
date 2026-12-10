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
