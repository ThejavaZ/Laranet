/* Laranet design system — plain CSS, no build step. Edit freely.
   Palette: official Laranet branding (indigo, coral, orange, amber). */
:root {
    color-scheme: light;
    --laranet-indigo: #13194b;
    --laranet-coral: #ff4136;
    --laranet-coral-hover: #d9342c;
    --laranet-orange: #ff9e2a;
    --laranet-amber: #ffd55a;
    --canvas: #f4f6fc;
    --surface: #ffffff;
    --surface-soft: #f8f9fe;
    --border: #dce2f0;
    --ink: #13194b;
    --body-ink: #334155;
    --muted: #64748b;
    --accent: var(--laranet-indigo);
    --accent-soft: #eef1fb;
    --success-bg: #e7f8ee;
    --success-ink: #166534;
    --warning-bg: #fff6e5;
    --warning-ink: #7a4b00;
    --danger-bg: #fff0ef;
    --danger-ink: #a1261f;
    --radius: 0.75rem;
    --shadow: 0 10px 30px rgba(19, 25, 75, 0.08);
    --focus-ring: var(--laranet-coral);
}

* {
    box-sizing: border-box;
}

html,
body {
    min-height: 100%;
}

body {
    margin: 0;
    font-family: ui-sans-serif, system-ui, -apple-system, "Segoe UI", sans-serif;
    color: var(--body-ink);
    background: var(--canvas);
    line-height: 1.55;
}

h1, h2, h3, h4 {
    color: var(--ink);
    line-height: 1.25;
    margin: 0;
}

p {
    margin: 0 0 1rem;
}

a {
    color: var(--laranet-indigo);
    text-underline-offset: 3px;
}

a:hover {
    color: var(--laranet-coral);
}

:focus-visible {
    outline: 2px solid var(--focus-ring);
    outline-offset: 2px;
}

.sr-only {
    position: absolute;
    width: 1px;
    height: 1px;
    padding: 0;
    margin: -1px;
    overflow: hidden;
    clip: rect(0, 0, 0, 0);
    white-space: nowrap;
    border: 0;
}

/* Shell: sidebar + topbar ------------------------------------------------ */
.app-shell {
    min-height: 100vh;
    display: flex;
}

.sidebar {
    flex: 0 0 15.5rem;
    width: 15.5rem;
    display: flex;
    flex-direction: column;
    position: sticky;
    top: 0;
    height: 100vh;
    overflow-y: auto;
    background: var(--laranet-indigo);
    color: rgba(255, 255, 255, 0.82);
}

.sidebar-brand {
    display: flex;
    align-items: center;
    gap: 0.6rem;
    padding: 1rem 1.1rem;
    border-bottom: 1px solid rgba(255, 255, 255, 0.12);
    color: #ffffff;
    font-weight: 700;
    text-decoration: none;
}

.sidebar-brand img {
    width: 1.9rem;
    height: 1.9rem;
    border-radius: 0.45rem;
}

.sidebar-scroll {
    flex: 1;
    display: flex;
    flex-direction: column;
    gap: 0.15rem;
    padding: 0.85rem 0.7rem 1.5rem;
}

.sidebar-label {
    margin: 1rem 0.55rem 0.35rem;
    font-size: 0.7rem;
    font-weight: 600;
    letter-spacing: 0.08em;
    text-transform: uppercase;
    color: rgba(255, 255, 255, 0.45);
}

.sidebar-link {
    display: flex;
    align-items: center;
    gap: 0.55rem;
    padding: 0.55rem 0.7rem;
    border-radius: 0.5rem;
    color: rgba(255, 255, 255, 0.82);
    font-size: 0.9rem;
    font-weight: 500;
    text-decoration: none;
}

.sidebar-link:hover {
    background: rgba(255, 255, 255, 0.08);
    color: #ffffff;
}

.sidebar-link[aria-current="page"] {
    background: rgba(255, 255, 255, 0.14);
    color: #ffffff;
    box-shadow: inset 3px 0 0 var(--laranet-amber);
}

.app-column {
    flex: 1;
    min-width: 0;
    display: flex;
    flex-direction: column;
}

.topbar {
    position: sticky;
    top: 0;
    z-index: 20;
    display: flex;
    align-items: center;
    gap: 0.75rem;
    padding: 0.6rem clamp(1rem, 4vw, 2rem);
    border-bottom: 1px solid var(--border);
    background: rgba(255, 255, 255, 0.96);
}

.topbar-title {
    font-weight: 700;
    color: var(--ink);
}

.topbar-actions {
    margin-left: auto;
    display: flex;
    align-items: center;
    gap: 0.7rem;
}

.sidebar-toggle {
    display: none;
    align-items: center;
    justify-content: center;
    width: 2.1rem;
    height: 2.1rem;
    padding: 0;
    border: 1px solid var(--border);
    border-radius: 0.5rem;
    background: var(--surface);
    color: var(--ink);
    cursor: pointer;
}

.env-badge {
    padding: 0.15rem 0.55rem;
    border-radius: 999px;
    background: var(--warning-bg);
    color: var(--warning-ink);
    font-size: 0.72rem;
    font-weight: 700;
    letter-spacing: 0.04em;
    text-transform: uppercase;
}

.avatar-menu {
    position: relative;
}

.avatar-menu > summary {
    display: flex;
    list-style: none;
    cursor: pointer;
    border-radius: 50%;
}

.avatar-menu > summary::-webkit-details-marker {
    display: none;
}

.avatar-menu-panel {
    position: absolute;
    top: calc(100% + 0.5rem);
    right: 0;
    z-index: 30;
    display: flex;
    flex-direction: column;
    min-width: 11rem;
    padding: 0.4rem;
    border: 1px solid var(--border);
    border-radius: 0.6rem;
    background: var(--surface);
    box-shadow: var(--shadow);
}

.avatar-menu-panel a,
.avatar-menu-panel button {
    display: block;
    width: 100%;
    padding: 0.5rem 0.65rem;
    border: 0;
    border-radius: 0.4rem;
    background: transparent;
    color: var(--ink);
    font: inherit;
    font-size: 0.875rem;
    text-align: left;
    text-decoration: none;
    cursor: pointer;
}

.avatar-menu-panel a:hover,
.avatar-menu-panel button:hover {
    background: var(--accent-soft);
    color: var(--laranet-coral);
}

.app-main {
    flex: 1;
    width: min(74rem, 100%);
    margin: 0 auto;
    padding: 2rem clamp(1rem, 5vw, 4rem);
}

.site-footer {
    padding: 1.25rem clamp(1rem, 5vw, 4rem);
    border-top: 1px solid var(--border);
    color: var(--muted);
    font-size: 0.82rem;
    text-align: center;
}

@media (max-width: 900px) {
    .sidebar {
        position: fixed;
        top: 0;
        left: 0;
        bottom: 0;
        transform: translateX(-100%);
        transition: transform 0.2s ease;
        z-index: 40;
        box-shadow: 0 0 0 100vmax rgba(19, 25, 75, 0);
    }

    .sidebar.is-open {
        transform: none;
        box-shadow: 0 0 0 100vmax rgba(19, 25, 75, 0.45);
    }

    .sidebar-toggle {
        display: inline-flex;
    }
}

/* Auth shell ------------------------------------------------------------ */
.auth-shell {
    min-height: 100vh;
    display: grid;
    place-items: center;
    padding: 2rem 1rem;
    background: radial-gradient(circle at 12% 18%, rgba(255, 213, 90, 0.25), transparent 32%),
                radial-gradient(circle at 88% 82%, rgba(255, 65, 54, 0.12), transparent 35%),
                var(--canvas);
}

.auth-card {
    width: min(27rem, 100%);
    padding: 2rem;
    border: 1px solid var(--border);
    border-radius: 1rem;
    background: var(--surface);
    box-shadow: var(--shadow);
}

.auth-card h1 {
    font-size: 1.5rem;
    margin-bottom: 0.35rem;
}

.auth-card .subtitle {
    color: var(--muted);
    font-size: 0.9rem;
    margin-bottom: 1.5rem;
}

.auth-links {
    display: flex;
    justify-content: space-between;
    gap: 0.75rem;
    margin-top: 1.25rem;
    font-size: 0.875rem;
}

.auth-links a {
    font-weight: 600;
}

/* Buttons --------------------------------------------------------------- */
.btn {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    gap: 0.45rem;
    padding: 0.6rem 1.05rem;
    border: 1px solid transparent;
    border-radius: 0.6rem;
    font: inherit;
    font-size: 0.9rem;
    font-weight: 600;
    text-decoration: none;
    cursor: pointer;
    transition: background-color 0.15s ease, border-color 0.15s ease, color 0.15s ease;
}

.btn-block {
    width: 100%;
}

.btn-sm {
    padding: 0.35rem 0.7rem;
    font-size: 0.8rem;
}

.btn-primary {
    background: var(--laranet-coral);
    color: #ffffff;
    box-shadow: 0 6px 16px rgba(255, 65, 54, 0.22);
}

.btn-primary:hover {
    background: var(--laranet-coral-hover);
    color: #ffffff;
}

.btn-secondary {
    background: var(--laranet-indigo);
    color: #ffffff;
}

.btn-secondary:hover {
    background: #242d7d;
    color: #ffffff;
}

.btn-outline {
    background: var(--surface);
    border-color: var(--border);
    color: var(--ink);
}

.btn-outline:hover {
    border-color: var(--laranet-coral);
    color: var(--laranet-coral-hover);
}

.btn-link {
    background: transparent;
    color: var(--laranet-indigo);
    padding: 0;
}

.btn-link:hover {
    color: var(--laranet-coral);
}

.btn-ghost {
    background: transparent;
    color: inherit;
}

.btn-ghost:hover {
    color: var(--laranet-amber);
}

.btn:disabled {
    opacity: 0.55;
    cursor: not-allowed;
}

.btn-row {
    display: flex;
    flex-wrap: wrap;
    gap: 0.6rem;
}

/* Cards, badges, alerts ------------------------------------------------- */
.card {
    border: 1px solid var(--border);
    border-radius: var(--radius);
    background: var(--surface);
    box-shadow: var(--shadow);
    padding: 1.5rem;
}

.card-header {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    justify-content: space-between;
    gap: 0.75rem;
    margin-bottom: 1rem;
}

.card-header h1,
.card-header h2 {
    font-size: 1.35rem;
}

.badge {
    display: inline-flex;
    align-items: center;
    padding: 0.15rem 0.55rem;
    border-radius: 999px;
    font-size: 0.75rem;
    font-weight: 600;
    background: var(--accent-soft);
    color: var(--ink);
}

.badge-success { background: var(--success-bg); color: var(--success-ink); }
.badge-warning { background: var(--warning-bg); color: var(--warning-ink); }
.badge-danger  { background: var(--danger-bg); color: var(--danger-ink); }
.badge-neutral { background: var(--accent-soft); color: var(--ink); }

.alert {
    display: flex;
    align-items: flex-start;
    justify-content: space-between;
    gap: 0.75rem;
    padding: 0.75rem 1rem;
    margin-bottom: 1rem;
    border: 1px solid transparent;
    border-radius: 0.6rem;
    font-size: 0.9rem;
}

.alert-info    { background: var(--accent-soft); border-color: var(--border); color: var(--ink); }
.alert-success { background: var(--success-bg); border-color: #b7e4c7; color: var(--success-ink); }
.alert-warning { background: var(--warning-bg); border-color: #f5d99b; color: var(--warning-ink); }
.alert-error   { background: var(--danger-bg); border-color: #f5c2be; color: var(--danger-ink); }

.alert-dismiss {
    border: 0;
    background: transparent;
    color: inherit;
    font-size: 1.1rem;
    line-height: 1;
    cursor: pointer;
}

/* Forms ----------------------------------------------------------------- */
.form-field {
    margin-bottom: 1rem;
}

.form-label {
    display: block;
    margin-bottom: 0.35rem;
    font-size: 0.85rem;
    font-weight: 600;
    color: var(--ink);
}

.form-label .required {
    color: var(--laranet-coral);
}

.form-input {
    display: block;
    width: 100%;
    padding: 0.6rem 0.75rem;
    border: 1px solid var(--border);
    border-radius: 0.55rem;
    background: var(--surface);
    color: var(--ink);
    font: inherit;
    font-size: 0.92rem;
}

.form-input:focus {
    outline: none;
    border-color: var(--laranet-indigo);
    box-shadow: 0 0 0 3px rgba(19, 25, 75, 0.12);
}

.form-input[aria-invalid="true"] {
    border-color: var(--laranet-coral);
}

.form-hint {
    margin-top: 0.3rem;
    font-size: 0.78rem;
    color: var(--muted);
}

.form-error {
    margin-top: 0.3rem;
    font-size: 0.8rem;
    color: var(--danger-ink);
}

.checkbox-row {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    font-size: 0.875rem;
}

.password-wrap {
    position: relative;
}

.password-wrap .form-input {
    padding-right: 4.5rem;
}

.password-toggle {
    position: absolute;
    right: 0.4rem;
    top: 50%;
    transform: translateY(-50%);
    border: 0;
    background: transparent;
    color: var(--muted);
    font-size: 0.78rem;
    font-weight: 600;
    cursor: pointer;
}

/* Tables ---------------------------------------------------------------- */
.table-wrap {
    /* Never a scroll container: a computed overflow-y would clip the rows and the
       open row menu into a scrollable slice. Long values wrap instead (see td). */
    overflow: visible;
    border: 1px solid var(--border);
    border-radius: var(--radius);
    background: var(--surface);
}

.data-table {
    width: 100%;
    border-collapse: collapse;
    font-size: 0.9rem;
}

.data-table th,
.data-table td {
    padding: 0.75rem 1rem;
    text-align: left;
    border-bottom: 1px solid var(--border);
    vertical-align: middle;
    overflow-wrap: anywhere;
}

.data-table thead th {
    background: var(--surface-soft);
    color: var(--ink);
    font-size: 0.78rem;
    text-transform: uppercase;
    letter-spacing: 0.04em;
}

.data-table tbody tr:nth-child(even) {
    background: var(--surface-soft);
}

.data-table tbody tr:hover {
    background: var(--accent-soft);
}

.data-table tbody tr:last-child td {
    border-bottom: 0;
}

.data-table th a {
    color: inherit;
    text-decoration: none;
}

.table-toolbar {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    justify-content: space-between;
    gap: 0.75rem;
    margin-bottom: 1rem;
}

.table-toolbar form {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5rem;
    align-items: center;
}

.table-toolbar .form-input {
    width: min(18rem, 100%);
}

.empty-state {
    padding: 2.5rem 1.5rem;
    text-align: center;
    color: var(--muted);
}

.empty-state h3 {
    font-size: 1.1rem;
    margin-bottom: 0.35rem;
}

.empty-state .btn {
    margin-top: 1rem;
}

.dialog {
    width: min(32rem, calc(100% - 2rem));
    padding: 0;
    border: 0;
    border-radius: 1rem;
    background: transparent;
}

.dialog::backdrop {
    background: rgba(19, 25, 75, 0.55);
    backdrop-filter: blur(2px);
}

.dialog-card {
    padding: 1.5rem;
    border: 1px solid var(--border);
    border-radius: 1rem;
    background: var(--surface);
    box-shadow: 0 24px 70px rgba(19, 25, 75, 0.22);
}

.dialog-actions {
    justify-content: flex-end;
}

.ui-overlay {
    position: fixed;
    inset: 0;
    z-index: 100;
    display: none;
    place-items: center;
    background: rgba(19, 25, 75, 0.42);
    backdrop-filter: blur(2px);
}

.ui-overlay.is-visible,
.ui-overlay[aria-hidden="false"] {
    display: grid;
}

.overlay-content {
    display: inline-flex;
    align-items: center;
    gap: 0.7rem;
    padding: 1rem 1.25rem;
    border-radius: 0.75rem;
    background: var(--surface);
    color: var(--ink);
    box-shadow: var(--shadow);
    font-weight: 600;
}

.spinner {
    width: 1.1rem;
    height: 1.1rem;
    border: 2px solid var(--border);
    border-top-color: var(--laranet-coral);
    border-radius: 50%;
    animation: laranet-spin 0.8s linear infinite;
}

@keyframes laranet-spin {
    to { transform: rotate(360deg); }
}

.skeleton {
    display: block;
    border-radius: 0.4rem;
    background: linear-gradient(90deg, var(--surface-soft), #e5e9f5, var(--surface-soft));
    background-size: 200% 100%;
    animation: laranet-shimmer 1.4s ease-in-out infinite;
}

@keyframes laranet-shimmer {
    from { background-position: 200% 0; }
    to { background-position: -200% 0; }
}

.avatar {
    display: inline-grid;
    place-items: center;
    overflow: hidden;
    flex: 0 0 auto;
    border-radius: 50%;
    background: var(--laranet-indigo);
    color: #ffffff;
    font-weight: 700;
}

.avatar img {
    width: 100%;
    height: 100%;
    object-fit: cover;
}

.avatar-sm { width: 2rem; height: 2rem; font-size: 0.7rem; }
.avatar-md { width: 3rem; height: 3rem; font-size: 0.95rem; }
.avatar-lg { width: 5rem; height: 5rem; font-size: 1.5rem; }

.stat-grid {
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(10rem, 1fr));
    gap: 0.9rem;
}

.stat {
    padding: 1rem;
    border: 1px solid var(--border);
    border-radius: 0.65rem;
    background: var(--surface);
}

.stat-label,
.stat-detail {
    display: block;
    color: var(--muted);
    font-size: 0.78rem;
}

.stat-value {
    display: block;
    margin: 0.2rem 0;
    color: var(--ink);
    font-size: 1.35rem;
}

.profile-header {
    display: flex;
    align-items: center;
    gap: 1rem;
    margin-bottom: 1.5rem;
}

.profile-meta h1 {
    font-size: 1.5rem;
}

.profile-meta p {
    margin: 0.2rem 0 0;
    color: var(--muted);
}

.pagination {
    display: flex;
    align-items: center;
    justify-content: space-between;
    flex-wrap: wrap;
    gap: 0.75rem;
    margin-top: 1rem;
    font-size: 0.85rem;
    color: var(--muted);
}

/* Welcome --------------------------------------------------------------- */
.hero {
    padding: 2rem;
    border-radius: 1rem;
    border: 1px solid var(--border);
    background: linear-gradient(135deg, var(--laranet-indigo) 0%, #242d7d 100%);
    color: #ffffff;
}

.hero .brand,
.hero h1,
.hero h2 {
    color: #ffffff;
}

.hero .brand small {
    color: rgba(255, 255, 255, 0.75);
}

.hero p {
    color: rgba(255, 255, 255, 0.85);
    margin-bottom: 0;
}

.hero .btn-outline {
    background: rgba(255, 255, 255, 0.1);
    border-color: rgba(255, 255, 255, 0.35);
    color: #ffffff;
}

.hero .btn-outline:hover {
    background: var(--laranet-amber);
    border-color: var(--laranet-amber);
    color: var(--laranet-indigo);
}

.status-grid {
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(10rem, 1fr));
    gap: 0.9rem;
    margin: 1.5rem 0;
}

.status-tile {
    padding: 0.9rem 1rem;
    border: 1px solid var(--border);
    border-radius: 0.6rem;
    background: var(--surface);
}

.status-tile dt {
    font-size: 0.72rem;
    text-transform: uppercase;
    letter-spacing: 0.04em;
    color: var(--muted);
}

.status-tile dd {
    margin: 0.3rem 0 0;
    font-weight: 600;
    color: var(--ink);
}

.status-tile.running {
    border-color: #f5d99b;
    background: var(--warning-bg);
}

.status-tile.running dd {
    color: var(--warning-ink);
}


/* Toolbar, row menus, toasts, permission matrix --------------------------- */
.toolbar {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    justify-content: space-between;
    gap: 0.75rem;
    margin-bottom: 1rem;
}

.toolbar h1 {
    font-size: 1.4rem;
}

.toolbar-actions {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.6rem;
}

.toolbar-actions form {
    display: flex;
    flex-wrap: wrap;
    align-items: center;
    gap: 0.5rem;
}

.toolbar-actions .form-input {
    width: min(16rem, 100%);
}

.row-menu {
    position: relative;
    display: inline-block;
}

.row-menu > summary {
    display: inline-flex;
    align-items: center;
    justify-content: center;
    width: 2rem;
    height: 2rem;
    list-style: none;
    border: 1px solid var(--border);
    border-radius: 0.5rem;
    background: var(--surface);
    color: var(--ink);
    cursor: pointer;
    font-weight: 700;
}

.row-menu > summary::-webkit-details-marker {
    display: none;
}

.row-menu-panel {
    position: absolute;
    right: 0;
    top: calc(100% + 0.35rem);
    z-index: 25;
    display: flex;
    flex-direction: column;
    min-width: 10.5rem;
    padding: 0.35rem;
    border: 1px solid var(--border);
    border-radius: 0.6rem;
    background: var(--surface);
    box-shadow: var(--shadow);
}

.row-menu-panel a,
.row-menu-panel button {
    display: block;
    width: 100%;
    padding: 0.45rem 0.6rem;
    border: 0;
    border-radius: 0.4rem;
    background: transparent;
    color: var(--ink);
    font: inherit;
    font-size: 0.85rem;
    text-align: left;
    text-decoration: none;
    cursor: pointer;
}

.row-menu-panel a:hover,
.row-menu-panel button:hover {
    background: var(--accent-soft);
    color: var(--laranet-coral);
}

.toast-stack {
    position: fixed;
    right: 1rem;
    bottom: 1rem;
    z-index: 60;
    display: flex;
    flex-direction: column;
    gap: 0.5rem;
    max-width: min(24rem, calc(100vw - 2rem));
}

.toast {
    display: flex;
    align-items: center;
    gap: 0.6rem;
    padding: 0.7rem 1rem;
    border: 1px solid var(--border);
    border-left-width: 4px;
    border-radius: 0.6rem;
    background: var(--surface);
    box-shadow: var(--shadow);
    font-size: 0.875rem;
    animation: toast-in 0.18s ease-out;
}

.toast-success {
    border-left-color: var(--success-ink);
    color: var(--success-ink);
}

.toast-error {
    border-left-color: var(--laranet-coral);
    color: var(--danger-ink);
}

@keyframes toast-in {
    from {
        opacity: 0;
        transform: translateY(0.5rem);
    }
}

.matrix-group {
    padding: 0.85rem 1rem;
    border: 1px solid var(--border);
    border-radius: 0.6rem;
    background: var(--surface);
}

.matrix-group + .matrix-group {
    margin-top: 0.75rem;
}

.matrix-group-header {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 0.75rem;
    margin-bottom: 0.6rem;
}

.matrix-group-header h3 {
    font-size: 0.8rem;
    text-transform: uppercase;
    letter-spacing: 0.06em;
    color: var(--muted);
}

.matrix-items {
    display: grid;
    grid-template-columns: repeat(auto-fill, minmax(15rem, 1fr));
    gap: 0.45rem 1rem;
}

/* Responsive ------------------------------------------------------------ */
@media (max-width: 760px) {

    .toolbar {
        flex-direction: column;
        align-items: stretch;
    }

    .toolbar-actions {
        width: 100%;
    }

    .toolbar-actions form {
        flex: 1 1 auto;
        min-width: 0;
        flex-wrap: wrap;
    }

    .toolbar-actions .form-input {
        flex: 1 1 8rem;
        min-width: 0;
        width: auto;
    }

    .data-table thead {
        display: none;
    }

    .data-table,
    .data-table tbody,
    .data-table tr,
    .data-table td {
        display: block;
        width: 100%;
    }

    .data-table tbody tr {
        border-bottom: 1px solid var(--border);
        padding: 0.5rem 0;
    }

    .data-table td {
        display: flex;
        justify-content: space-between;
        gap: 1rem;
        border-bottom: 0;

        padding: 0.35rem 1rem;
    }

    .data-table td::before {
        content: attr(data-label);
        font-size: 0.75rem;
        font-weight: 600;
        text-transform: uppercase;
        color: var(--muted);
    }
}
