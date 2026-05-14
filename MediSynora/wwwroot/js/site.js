(() => {
  const iconMap = {
    "fa-heartbeat": "ecg_heart",
    "fa-bars": "menu",
    "fa-th-large": "dashboard",
    "fa-user-md": "stethoscope",
    "fa-calendar-alt": "calendar_month",
    "fa-folder-open": "folder_open",
    "fa-prescription": "prescriptions",
    "fa-file-invoice-dollar": "receipt_long",
    "fa-file-invoice": "receipt_long",
    "fa-sitemap": "account_tree",
    "fa-user-circle": "account_circle",
    "fa-sign-out-alt": "logout",
    "fa-user-plus": "person_add",
    "fa-video": "videocam",
    "fa-play-circle": "play_circle",
    "fa-robot": "smart_toy",
    "fa-calendar-check": "event_available",
    "fa-comments": "chat",
    "fa-briefcase-medical": "medical_services",
    "fa-star": "star",
    "fa-map-marker-alt": "location_on",
    "fa-external-link-alt": "open_in_new",
    "fa-twitter": "alternate_email",
    "fa-linkedin-in": "work",
    "fa-instagram": "photo_camera",
    "fa-check-circle": "check_circle",
    "fa-info-circle": "info",
    "fa-times": "close",
    "fa-file-medical": "clinical_notes",
    "fa-bell": "notifications",
    "fa-calendar-day": "today",
    "fa-clock": "schedule",
    "fa-users": "groups",
    "fa-rupee-sign": "currency_rupee",
    "fa-check": "check",
    "fa-sign-in-alt": "login"
    ,"fa-toggle-on": "toggle_on"
    ,"fa-edit": "edit"
    ,"fa-home": "home"
    ,"fa-cogs": "settings"
    ,"fa-search": "search"
    ,"fa-calendar-plus": "edit_calendar"
    ,"fa-cloud-upload-alt": "cloud_upload"
    ,"fa-paperclip": "attach_file"
    ,"fa-paper-plane": "send"
    ,"fa-plus": "add"
    ,"fa-notes-medical": "note_alt"
    ,"fa-microphone": "mic"
    ,"fa-desktop": "desktop_windows"
    ,"fa-phone": "call"
    ,"fa-phone-slash": "call_end"
    ,"fa-calendar": "calendar_month"
    ,"fa-eye": "visibility"
    ,"fa-download": "download"
    ,"fa-share-alt": "share"
    ,"fa-upload": "upload"
  };

  const getStoredTheme = () => localStorage.getItem("medisynora-theme");
  const systemTheme = () => window.matchMedia("(prefers-color-scheme: dark)").matches ? "dark" : "light";
  const applyTheme = (theme) => {
    document.documentElement.dataset.theme = theme;
    document.querySelectorAll(".theme-toggle .material-symbols-rounded").forEach((icon) => {
      icon.textContent = theme === "dark" ? "light_mode" : "dark_mode";
    });
  };

  const addRipple = (event) => {
    const target = event.currentTarget;
    if (target.disabled) return;

    const rect = target.getBoundingClientRect();
    const size = Math.max(rect.width, rect.height);
    const ripple = document.createElement("span");
    ripple.className = "md-ripple";
    ripple.style.width = `${size}px`;
    ripple.style.height = `${size}px`;
    ripple.style.left = `${event.clientX - rect.left}px`;
    ripple.style.top = `${event.clientY - rect.top}px`;
    target.appendChild(ripple);
    ripple.addEventListener("animationend", () => ripple.remove(), { once: true });
  };

  const convertIcons = () => {
    document.querySelectorAll("i[class*='fa-']").forEach((icon) => {
      const mapped = Object.keys(iconMap).find((className) => icon.classList.contains(className));
      if (!mapped) return;

      const materialIcon = document.createElement("span");
      materialIcon.className = "material-symbols-rounded";
      materialIcon.textContent = iconMap[mapped];
      if (icon.classList.contains("me-1")) materialIcon.classList.add("me-1");
      if (icon.classList.contains("me-2")) materialIcon.classList.add("me-2");
      if (icon.classList.contains("ms-1")) materialIcon.classList.add("ms-1");
      if (icon.classList.contains("text-white")) materialIcon.classList.add("text-white");
      materialIcon.style.cssText = icon.getAttribute("style") || "";
      icon.replaceWith(materialIcon);
    });
  };

  const applyIconFallback = async () => {
    if (document.fonts && await document.fonts.ready.then(() => document.fonts.check("24px 'Material Symbols Rounded'"))) {
      return;
    }

    const fallback = {
      account_circle: "◎",
      account_tree: "⌘",
      add: "+",
      alternate_email: "@",
      calendar_month: "□",
      call: "☎",
      chat: "✉",
      check: "✓",
      check_circle: "✓",
      clinical_notes: "□",
      cloud_upload: "↑",
      currency_rupee: "₨",
      dark_mode: "◐",
      dashboard: "▦",
      download: "↓",
      ecg_heart: "♡",
      edit: "✎",
      edit_calendar: "+",
      event_available: "✓",
      folder_open: "▣",
      groups: "●",
      health_and_safety: "♡",
      home: "⌂",
      info: "i",
      light_mode: "☼",
      location_on: "⌖",
      login: "↪",
      logout: "↩",
      menu: "☰",
      medical_services: "+",
      mic: "◉",
      note_alt: "□",
      notifications: "!",
      open_in_new: "↗",
      person_add: "+",
      photo_camera: "□",
      play_circle: "▷",
      prescriptions: "Rx",
      radiology: "X",
      receipt_long: "▤",
      schedule: "◷",
      search: "⌕",
      send: "➤",
      settings: "⚙",
      share: "↗",
      smart_toy: "AI",
      star: "★",
      stethoscope: "+",
      today: "□",
      upload: "↑",
      video_call: "▣",
      videocam: "▣",
      visibility: "◉",
      work: "□"
    };

    document.documentElement.classList.add("material-icons-fallback");
    document.querySelectorAll(".material-symbols-rounded").forEach((icon) => {
      const name = icon.textContent?.trim() || "";
      icon.textContent = fallback[name] || "";
    });
  };

  const ensureThemeToggle = () => {
    if (document.querySelector(".theme-toggle")) return;

    const button = document.createElement("button");
    button.type = "button";
    button.className = "theme-toggle";
    button.setAttribute("aria-label", "Toggle color theme");
    button.innerHTML = '<span class="material-symbols-rounded">dark_mode</span>';
    button.addEventListener("click", () => {
      const nextTheme = document.documentElement.dataset.theme === "dark" ? "light" : "dark";
      localStorage.setItem("medisynora-theme", nextTheme);
      applyTheme(nextTheme);
    });

    const navActions = document.querySelector(".navbar .navbar-nav:last-child");
    if (navActions) {
      const item = document.createElement("li");
      item.className = "nav-item d-flex align-items-center";
      item.appendChild(button);
      navActions.prepend(item);
      return;
    }

    button.style.position = "fixed";
    button.style.top = "18px";
    button.style.right = "18px";
    button.style.zIndex = "20";
    document.body.appendChild(button);
  };

  applyTheme(getStoredTheme() || systemTheme());

  document.addEventListener("DOMContentLoaded", () => {
    convertIcons();
    applyIconFallback();
    ensureThemeToggle();
    applyTheme(getStoredTheme() || document.documentElement.dataset.theme || systemTheme());

    document.querySelectorAll("[data-sidebar-toggle]").forEach((button) => {
      button.addEventListener("click", () => document.body.classList.toggle("sidebar-open"));
    });

    document.querySelectorAll("[data-chatbot-toggle]").forEach((button) => {
      button.addEventListener("click", () => button.closest(".portal-chatbot")?.classList.toggle("open"));
    });

    document
      .querySelectorAll(".btn, .btn-p, .btn-s, button, .nav-link, [role='button'], .dropdown-item")
      .forEach((element) => element.addEventListener("pointerdown", addRipple));
  });
})();
