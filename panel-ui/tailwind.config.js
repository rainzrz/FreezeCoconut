/** @type {import('tailwindcss').Config} */
export default {
  content: ["./index.html", "./src/**/*.{ts,tsx}"],
  theme: {
    extend: {
      // Janela baixa (ex.: 1100x620): compacta o hero para o preview caber.
      screens: {
        short: { raw: "(max-height: 780px)" },
      },
      colors: {
        // Neutros via tokens (index.css), com suporte a alpha: bg-fg/5, text-txt-mid/80…
        bg: "rgb(var(--bg) / <alpha-value>)",
        sidebar: "rgb(var(--sidebar) / <alpha-value>)",
        surface: "rgb(var(--surface) / <alpha-value>)",
        surface2: "rgb(var(--surface-2) / <alpha-value>)",
        elev: "rgb(var(--bg-elev) / <alpha-value>)",
        fg: "rgb(var(--fg) / <alpha-value>)",
        ink: {
          0: "rgb(var(--bg) / <alpha-value>)",
          2: "rgb(var(--bg-elev) / <alpha-value>)",
        },
        accent: {
          DEFAULT: "rgb(var(--accent-rgb) / <alpha-value>)",
          2: "var(--accent-2)",
          soft: "var(--accent-soft)",
          fg: "var(--accent-fg)",
        },
        line: "var(--line)",
        border: "var(--border)",
        txt: {
          hi: "rgb(var(--txt-hi) / <alpha-value>)",
          mid: "rgb(var(--txt-mid) / <alpha-value>)",
          lo: "rgb(var(--txt-lo) / <alpha-value>)",
        },
      },
      // Escala tipográfica: display > title > body > label > caption.
      fontSize: {
        display: ["clamp(26px,3.4vw,40px)", { lineHeight: "1.08", letterSpacing: "-0.02em" }],
        title: ["15px", { lineHeight: "1.3", fontWeight: "600" }],
        body: ["13px", { lineHeight: "1.55" }],
        label: ["10.5px", { lineHeight: "1.3", letterSpacing: "0.04em", fontWeight: "600" }],
        caption: ["10.5px", { lineHeight: "1.45" }],
      },
      fontFamily: {
        sans: ['"Plus Jakarta Sans"', "Inter", "system-ui", "sans-serif"],
      },
      borderRadius: {
        lg: "var(--radius-sm)",
        xl: "var(--radius-md)",
        "2xl": "var(--radius-lg)",
        "3xl": "var(--radius-xl)",
      },
      boxShadow: {
        glow: "0 0 24px var(--accent-soft)",
        card: "var(--shadow-card)",
        "card-hover": "var(--shadow-card-hover)",
        pop: "var(--shadow-pop)",
      },
      backdropBlur: {
        xs: "2px",
      },
      transitionTimingFunction: {
        smooth: "var(--ease)",
      },
    },
  },
  plugins: [],
};
