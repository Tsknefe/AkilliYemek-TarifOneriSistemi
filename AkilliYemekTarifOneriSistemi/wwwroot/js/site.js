(() => {
  const $ = (s, r = document) => r.querySelector(s);
  const $$ = (s, r = document) => [...r.querySelectorAll(s)];
  const fold = s => s.toLocaleLowerCase("tr").replace(/ı/g, "i").normalize("NFD").replace(/[\u0300-\u036f]/g, "");

  const menu = $(".menu-btn");
  menu?.addEventListener("click", () => {
    const open = $(".nav").classList.toggle("open");
    menu.setAttribute("aria-expanded", open);
  });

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
