// Turkish decimal comma support for jquery-validate (client side matches the tr-TR server culture).
(function ($) {
    if (!$ || !$.validator) return;
    $.validator.methods.number = function (value, element) {
        return this.optional(element) || /^-?(?:\d+|\d{1,3}(?:\.\d{3})+)(?:,\d+)?$/.test(value) || /^-?\d+(?:\.\d+)?$/.test(value);
    };
    $.validator.methods.range = function (value, element, param) {
        var v = parseFloat(String(value).replace(/\./g, '').replace(',', '.'));
        return this.optional(element) || (v >= param[0] && v <= param[1]);
    };
    $.validator.methods.date = function (value, element) {
        return this.optional(element) || /^\d{4}-\d{2}-\d{2}$/.test(value) || /^\d{1,2}[./]\d{1,2}[./]\d{4}$/.test(value);
    };
})(window.jQuery);

// Mobile navigation: panel drawer and public menu.
(function () {
    function wire(btnId, targetId, scrimId) {
        var btn = document.getElementById(btnId), target = document.getElementById(targetId), scrim = scrimId && document.getElementById(scrimId);
        if (!btn || !target) return;
        function set(open) {
            target.classList.toggle('open', open);
            if (scrim) scrim.classList.toggle('open', open);
            btn.setAttribute('aria-expanded', open ? 'true' : 'false');
        }
        btn.addEventListener('click', function () { set(!target.classList.contains('open')); });
        if (scrim) scrim.addEventListener('click', function () { set(false); });
        document.addEventListener('keydown', function (e) { if (e.key === 'Escape') set(false); });
    }
    wire('sideBtn', 'side', 'scrim');
    wire('navBtn', 'navLinks', null);
})();
