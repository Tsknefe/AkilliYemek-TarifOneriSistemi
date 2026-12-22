(() => {
  const $ = (s, r = document) => r.querySelector(s);
  const $$ = (s, r = document) => [...r.querySelectorAll(s)];
  const fold = s => s.toLocaleLowerCase("tr").replace(/ı/g, "i").normalize("NFD").replace(/[\u0300-\u036f]/g, "");

  const menu = $(".menu-btn");
  menu?.addEventListener("click", () => {
    const open = $(".nav").classList.toggle("open");
    menu.setAttribute("aria-expanded", open);
  });

  const hero = $("[data-hero]");
  if (hero) {
    const text = $("textarea", hero), plate = $("[data-tabak]"), tiles = $$(".tile", hero);
    const join = n => n.length < 2 ? n.join("") : n.slice(0, -1).join(", ") + " ve " + n[n.length - 1].toLocaleLowerCase("tr");
    const sentence = n => n.length ? join(n.map((x, i) => i ? x.toLocaleLowerCase("tr") : x)) + " var" : "";
    const names = () => tiles.filter(t => t.getAttribute("aria-pressed") === "true").map(t => t.dataset.name);
    let written = sentence(names());
    const layout = () => {
      const items = $$("img", plate), names = [...new Set(items.map(i => i.dataset.of))];
      const queue = names.map(n => items.filter(i => i.dataset.of === n)), mixed = [];
      while (queue.some(q => q.length)) queue.forEach(q => q.length && mixed.push(q.shift()));
      const size = Math.min(27, 74 / Math.sqrt(mixed.length || 1));
      mixed.forEach((img, i) => {
        const a = (i * 137.5 - 60) * Math.PI / 180, r = 27 * Math.sqrt((i + .45) / mixed.length);
        img.style.left = 50 + r * Math.cos(a) + "%";
        img.style.top = 50 + r * Math.sin(a) + "%";
        img.style.width = size + "%";
      });
    };
    const drop = tile => {
      for (let k = 0; k < 4; k++) {
        const img = new Image();
        img.src = $("img", tile).src; img.alt = ""; img.dataset.of = tile.dataset.name;
        img.style.setProperty("--a", (tiles.indexOf(tile) * 47 + k * 85) % 360 + "deg");
        img.style.animationDelay = k * 60 + "ms";
        plate.append(img);
      }
    };
    tiles.forEach(t => {
      if (t.getAttribute("aria-pressed") === "true") drop(t);
      t.addEventListener("click", () => {
        const on = t.getAttribute("aria-pressed") !== "true";
        t.setAttribute("aria-pressed", on);
        if (on) drop(t); else $$("img", plate).filter(i => i.dataset.of === t.dataset.name).forEach(i => i.remove());
        layout();
        const next = sentence(names());
        text.value = text.value.startsWith(written) ? next + text.value.slice(written.length) : next;
        written = next;
      });
    });
    layout();
  }

  const portion = $("[data-porsiyon]");
  if (portion) {
    const base = +portion.dataset.porsiyon;
    let now = base;
    $$("button", portion).forEach((b, i) => b.addEventListener("click", () => {
      now = Math.min(24, Math.max(1, now + (i ? 1 : -1)));
      $(".num", portion).textContent = now;
      $$("[data-miktar]").forEach(m => {
        const v = m.dataset.miktar * now / base;
        m.textContent = v.toLocaleString("tr", { maximumFractionDigits: v < 10 ? 2 : 0 }) + " " + m.dataset.birim;
      });
    }));
  }

  const board = $("[data-pano]");
  if (board) {
    try { board.scrollLeft = +sessionStorage.getItem("pano") || 0; scrollTo(0, +sessionStorage.getItem("pano-y") || 0); sessionStorage.removeItem("pano-y"); } catch { }
    board.addEventListener("submit", () => { try { sessionStorage.setItem("pano", board.scrollLeft); sessionStorage.setItem("pano-y", scrollY); } catch { } });
  }

  const search = $("[data-pick-search]");
  search?.addEventListener("input", () => {
    const q = fold(search.value.trim());
    $$(".aisle").forEach(a => {
      let any = false;
      $$(".pick", a).forEach(p => {
        const show = !q || fold(p.textContent).includes(q) || $("input", p).checked;
        p.hidden = !show;
        any ||= show;
      });
      a.hidden = !any;
    });
  });

  $$("form[data-auto]").forEach(f => f.addEventListener("change", () => f.submit()));

  $$("form[data-confirm]").forEach(f => f.addEventListener("submit", e => {
    if (!confirm(f.dataset.confirm)) e.preventDefault();
  }));

  const dialog = $("#ikame");
  $$("[data-sub]").forEach(b => b.addEventListener("click", async () => {
    const body = $("[data-body]", dialog);
    body.innerHTML = "<p>Seçenekler aranıyor…</p>";
    dialog.showModal();
    try {
      const res = await fetch(b.dataset.sub);
      body.innerHTML = res.ok ? await res.text()
        : res.status === 429 ? "<p>Çok sık istek yapıldı. Bir dakika sonra tekrar dene.</p>"
        : "<p>Seçenekler alınamadı. Tekrar dene.</p>";
    } catch {
      body.innerHTML = "<p>Bağlantı kurulamadı. İnternetini kontrol edip tekrar dene.</p>";
    }
  }));

  const shop = $("[data-shop]");
  if (shop) {
    const key = "alisveris-" + shop.dataset.shop;
    let done = [];
    try { done = JSON.parse(localStorage.getItem(key)) || []; } catch { }
    $$("input", shop).forEach(i => {
      i.checked = done.includes(i.value);
      i.addEventListener("change", () => {
        try { localStorage.setItem(key, JSON.stringify($$("input:checked", shop).map(x => x.value))); } catch { }
      });
    });
  }

  const chat = $("[data-chat]");
  if (chat) {
    chat.scrollTop = chat.scrollHeight;
    let last = chat.dataset.last;
    const poll = async () => {
      if (!document.hidden) {
        try {
          const url = new URL(chat.dataset.chat, location);
          if (last) url.searchParams.set("afterUtc", last);
          for (const m of await (await fetch(url)).json()) {
            const el = document.createElement("div");
            const mine = m.senderRole === chat.dataset.me;
            el.className = "msg" + (mine ? " me" : "");
            const time = document.createElement("small");
            time.textContent = new Date(m.createdAtUtc).toLocaleTimeString("tr", { hour: "2-digit", minute: "2-digit" });
            el.append(time, m.message);
            chat.append(el);
            last = m.createdAtUtc;
            $("[data-empty]", chat)?.remove();
            chat.scrollTop = chat.scrollHeight;
          }
        } catch { }
      }
      setTimeout(poll, 4000);
    };
    setTimeout(poll, 4000);
  }
})();
