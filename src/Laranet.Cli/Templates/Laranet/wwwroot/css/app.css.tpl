/* Plain CSS for the generated application. Edit freely; there is no CSS build step. */
:root {
    color-scheme: light;
    --laranet-indigo: #13194b;
    --laranet-coral: #ff4136;
    --laranet-orange: #ff9e2a;
    --laranet-amber: #ffd55a;
    --bg-start: #f8fafc;
    --bg-end: #e0f2fe;
    --surface: #ffffff;
    --border: #e2e8f0;
    --ink: #1f2937;
    --muted: #64748b;
    --accent: var(--laranet-indigo);
    --accent-hover: #242d7d;
    --panel: #f1f5f9;
    --secondary: #e2e8f0;
    --secondary-hover: #cbd5e1;
    --secondary-ink: #334155;
    --running-bg: #fff8e6;
    --running-ink: #7a4b00;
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
    display: grid;
    place-items: center;
    padding: 2rem;
    font-family: ui-sans-serif, system-ui, -apple-system, "Segoe UI", sans-serif;
    color: var(--ink);
    background: linear-gradient(135deg, var(--bg-start) 0%, var(--bg-end) 100%);
}

.card {
    width: min(42rem, 100%);
    padding: 2.5rem;
    border: 1px solid var(--border);
    border-radius: 1rem;
    background: var(--surface);
    box-shadow: 0 12px 32px rgba(15, 23, 42, 0.08);
}

.brand {
    display: flex;
    align-items: center;
    gap: 0.75rem;
    margin-bottom: 2rem;
}

.logo {
    display: grid;
    place-items: center;
    width: 2.5rem;
    height: 2.5rem;
    border-radius: 0.75rem;
    background: var(--accent);
    color: #ffffff;
    font-weight: 700;
    font-size: 1.25rem;
}

.brand-text strong {
    display: block;
    line-height: 1.1;
}

.brand-text small {
    color: var(--muted);
}

h1 {
    margin: 0 0 0.5rem;
    font-size: 1.75rem;
}

p {
    color: #475569;
    line-height: 1.6;
}

.status {
    display: grid;
    grid-template-columns: repeat(auto-fit, minmax(9rem, 1fr));
    gap: 1rem;
    margin: 1.5rem 0;
}

.status > div {
    padding: 0.75rem 1rem;
    border-radius: 0.5rem;
    background: var(--panel);
}

.status dt {
    font-size: 0.75rem;
    text-transform: uppercase;
    letter-spacing: 0.03em;
    color: var(--muted);
}

.status dd {
    margin: 0.25rem 0 0;
    font-weight: 600;
}

.status > div.running {
    background: var(--running-bg);
}

.status > div.running dt,
.status > div.running dd {
    color: var(--running-ink);
}

.nav {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5rem;
}

.nav a {
    padding: 0.5rem 0.9rem;
    border-radius: 0.5rem;
    background: var(--accent);
    color: #ffffff;
    text-decoration: none;
    font-size: 0.875rem;
    transition: background-color 0.15s ease;
}

.nav a:hover {
    background: var(--accent-hover);
}

.nav a.secondary {
    background: var(--secondary);
    color: var(--secondary-ink);
}

.nav a.secondary:hover {
    background: var(--secondary-hover);
}

@media (max-width: 640px) {
    body {
        padding: 1rem;
    }

    .card {
        padding: 1.5rem;
    }
}

.site-shell {
    min-height: 100vh;
    display: flex;
    flex-direction: column;
}

.topbar {
    padding: 0.6rem 1.5rem;
    background: var(--laranet-indigo, #13194b);
    color: #ffffff;
    font-size: 0.8rem;
    text-align: center;
}

.site-navbar {
    display: flex;
    align-items: center;
    justify-content: space-between;
    gap: 1rem;
    padding: 1rem clamp(1rem, 5vw, 4rem);
    border-bottom: 1px solid var(--border);
    background: rgba(255, 255, 255, 0.96);
}

.site-brand {
    display: inline-flex;
    align-items: center;
    gap: 0.65rem;
    color: var(--ink);
    font-weight: 700;
    text-decoration: none;
}

.site-brand .logo { width: 2rem; height: 2rem; font-size: 1rem; }

.site-nav-links {
    display: flex;
    flex-wrap: wrap;
    gap: 0.75rem;
    align-items: center;
}

.site-nav-links a {
    color: var(--secondary-ink);
    font-size: 0.9rem;
    text-decoration: none;
}

.site-nav-links a:hover { color: var(--accent); }

.site-main {
    flex: 1;
    width: min(72rem, 100%);
    margin: 0 auto;
    padding: 2rem clamp(1rem, 5vw, 4rem);
}

.site-footer {
    padding: 1.5rem clamp(1rem, 5vw, 4rem);
    border-top: 1px solid var(--border);
    color: var(--muted);
    font-size: 0.85rem;
    text-align: center;
}

@media (max-width: 640px) {
    .site-navbar { align-items: flex-start; flex-direction: column; }
}
