// AgendaLabs - notificações (toasts) e modal de confirmação
(function () {
    'use strict';

    window.escapeHtml = function (text) {
        const div = document.createElement('div');
        div.textContent = text == null ? '' : String(text);
        return div.innerHTML;
    };

    document.addEventListener('DOMContentLoaded', function () {
        // Exibe as notificações vindas do servidor (TempData)
        document.querySelectorAll('.toast').forEach(function (el) {
            bootstrap.Toast.getOrCreateInstance(el).show();
        });

        const modalEl = document.getElementById('confirmModal');
        if (!modalEl) return;

        const modal = bootstrap.Modal.getOrCreateInstance(modalEl);
        const titleEl = document.getElementById('confirmModalTitle');
        const bodyEl = document.getElementById('confirmModalBody');
        const okBtn = document.getElementById('confirmModalOk');
        let pendingForm = null;

        okBtn.addEventListener('click', function () {
            if (!pendingForm) return;
            const form = pendingForm;
            pendingForm = null;
            form.dataset.confirmed = '1';
            okBtn.disabled = true;
            form.submit();
        });

        modalEl.addEventListener('hidden.bs.modal', function () {
            pendingForm = null;
            okBtn.disabled = false;
        });

        // Qualquer <form data-confirm="..."> pede confirmação antes de enviar.
        // data-confirm-builder="nomeDaFuncao" permite montar um resumo em HTML.
        document.addEventListener('submit', function (e) {
            const form = e.target;
            if (!(form instanceof HTMLFormElement) || !form.dataset.confirm) return;
            if (form.dataset.confirmed === '1' || e.defaultPrevented) return;
            if (window.jQuery && jQuery.fn.valid && jQuery(form).data('validator') && !jQuery(form).valid()) return;

            e.preventDefault();

            const builder = form.dataset.confirmBuilder && window[form.dataset.confirmBuilder];
            if (typeof builder === 'function') {
                bodyEl.innerHTML = builder(form);
            } else {
                bodyEl.textContent = form.dataset.confirm;
            }

            titleEl.textContent = form.dataset.confirmTitle || 'Confirmação';
            okBtn.className = 'btn ' + (form.dataset.confirmButton || 'btn-primary');
            okBtn.textContent = form.dataset.confirmLabel || 'Confirmar';
            pendingForm = form;
            modal.show();
        });
    });
})();
