// Plain JavaScript entry point. No bundler or build step: edit this file directly.
// Progressive enhancement only; every view works without JavaScript.

document.addEventListener('DOMContentLoaded', () => {
    document.querySelectorAll('[data-password-toggle]').forEach((button) => {
        button.addEventListener('click', () => {
            const input = document.getElementById(button.dataset.passwordToggle);
            if (!input) return;

            const show = input.type === 'password';
            input.type = show ? 'text' : 'password';
            button.textContent = show ? 'Hide' : 'Show';
            button.setAttribute('aria-pressed', String(show));
        });
    });

    const sidebar = document.getElementById('sidebar');

    document.querySelectorAll('[data-sidebar-toggle]').forEach((button) => {
        button.addEventListener('click', () => {
            const open = sidebar?.classList.toggle('is-open') ?? false;
            button.setAttribute('aria-expanded', String(open));
        });
    });

    document.querySelectorAll('[data-dismiss-alert]').forEach((button) => {
        button.addEventListener('click', () => button.closest('.alert')?.remove());
    });

    document.querySelectorAll('[data-confirm]').forEach((form) => {
        form.addEventListener('submit', (event) => {
            if (!window.confirm(form.dataset.confirm)) {
                event.preventDefault();
            }
        });
    });

    document.querySelectorAll('[data-dialog-open]').forEach((button) => {
        button.addEventListener('click', () => {
            const dialog = document.getElementById(button.dataset.dialogOpen);
            if (dialog?.showModal) dialog.showModal();
        });
    });

    document.querySelectorAll('[data-dialog-close]').forEach((button) => {
        button.addEventListener('click', () => {
            const dialog = document.getElementById(button.dataset.dialogClose);
            if (dialog?.open) dialog.close();
        });
    });

    document.querySelectorAll('[data-dialog-confirm]').forEach((button) => {
        button.addEventListener('click', () => {
            const dialog = document.getElementById(button.dataset.dialogConfirm);
            if (dialog?.open) dialog.close('confirm');
        });
    });

    document.querySelectorAll('[data-overlay-trigger]').forEach((button) => {
        button.addEventListener('click', () => {
            const overlay = document.getElementById(button.dataset.overlayTrigger);
            if (overlay) {
                overlay.classList.add('is-visible');
                overlay.setAttribute('aria-hidden', 'false');
            }
        });
    });
});
