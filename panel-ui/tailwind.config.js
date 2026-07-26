/** @type {import('tailwindcss').Config} */
export default {
  content: ["./index.html", "./src/**/*.{ts,tsx}"],
  theme: {
    extend: {
      colors: {
        // Fundos dark fixos
        ink: {
          0: "#0B0B0F",
          1: "#121218",
          2: "#17171F",
          3: "#1E1E28",
        },
        // Acento derivado da cor livre (CSS variables)
        accent: {
          DEFAULT: "var(--accent)",
          2: "var(--accent-2)",
          soft: "var(--accent-soft)",
          fg: "var(--accent-fg)",
        },
        line: "var(--line)",
        txt: {
          hi: "#F5F6FA",
          mid: "#A0A4B2",
          lo: "#606574",
        },
      },
      fontFamily: {
        sans: ['"Plus Jakarta Sans"', "Inter", "system-ui", "sans-serif"],
      },
      borderRadius: {
        xl: "16px",
        "2xl": "20px",
        "3xl": "24px",
      },
      boxShadow: {
        glow: "0 0 24px var(--accent-soft)",
        card: "0 12px 40px rgba(0,0,0,0.45)",
      },
      backdropBlur: {
        xs: "2px",
      },
      transitionTimingFunction: {
        smooth: "cubic-bezier(0.4, 0, 0.2, 1)",
      },
    },
  },
  plugins: [],
};
