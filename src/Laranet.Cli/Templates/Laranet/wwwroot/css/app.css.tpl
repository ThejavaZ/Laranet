/* Plain CSS for the generated application. Edit freely; there is no CSS build step. */
:root {
    color-scheme: light;
    --bg-start: #f8fafc;
    --bg-end: #e0f2fe;
    --surface: #ffffff;
    --border: #e2e8f0;
    --ink: #1f2937;
    --muted: #64748b;
    --accent: #0284c7;
    --accent-hover: #0369a1;
    --panel: #f1f5f9;
    --secondary: #e2e8f0;
    --secondary-hover: #cbd5e1;
    --secondary-ink: #334155;
    --running-bg: #ecfdf5;
    --running-ink: #065f46;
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
