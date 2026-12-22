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

  // Adımda süre geçiyorsa yanına sayaç koyar.
  $$(".steps li").forEach(li => {
    const m = $("span", li).textContent.match(/(\d+)(?:\s*-\s*(\d+))?\s*(dakika|dk|saat)/i);
    if (!m) return;
    const total = +(m[2] ?? m[1]) * (/saat/i.test(m[3]) ? 3600 : 60);
    const b = document.createElement("button");
    b.type = "button"; b.className = "sayac num";
    let end = 0, timer = 0;
    const face = s => `${Math.floor(s / 60)}:${String(s % 60).padStart(2, "0")}`;
    const reset = () => { clearInterval(timer); end = 0; b.classList.remove("calisiyor", "bitti"); b.style.setProperty("--oran", 0); b.textContent = `${total / 60} dk başlat`; };
    const tick = () => {
      const left = Math.max(0, Math.round((end - Date.now()) / 1000));
      b.textContent = left ? face(left) : "Süre doldu";
      b.style.setProperty("--oran", 1 - left / total);
      if (left) return;
      clearInterval(timer);
      b.classList.replace("calisiyor", "bitti");
      navigator.vibrate?.([300, 150, 300]);
      try {
        const audio = new AudioContext();
        [0, .35, .7].forEach(t => { const o = audio.createOscillator(), g = audio.createGain(); o.frequency.value = 880; g.gain.setValueAtTime(.2, audio.currentTime + t); g.gain.exponentialRampToValueAtTime(.001, audio.currentTime + t + .3); o.connect(g).connect(audio.destination); o.start(audio.currentTime + t); o.stop(audio.currentTime + t + .3); });
      } catch { }
    };
    b.addEventListener("click", () => {
      if (end) return reset();
      end = Date.now() + total * 1000; b.classList.add("calisiyor"); tick(); timer = setInterval(tick, 250);
    });
    reset();
    li.append(b);
  });

  // Görünür olunca dolan halka ve çubuklar.
  const seen = new IntersectionObserver(es => es.forEach(e => { if (e.isIntersecting) { e.target.classList.add("goruldu"); seen.unobserve(e.target); } }), { threshold: .35 });
  $$("[data-gor], .gun header .bar").forEach(el => seen.observe(el));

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

  // Fiyat girişi: listede arama, dolu satır sayısı, fiş seçilince gönderme.
  const rows = $$("[data-satir]");
  if (rows.length) {
    $("[data-satir-ara]").addEventListener("input", e => {
      const q = fold(e.target.value.trim());
      rows.forEach(r => r.hidden = q && !fold(r.dataset.satir).includes(q));
      $$("[data-reyon]").forEach(h => { let n = h.nextElementSibling, any = false; while (n?.matches("[data-satir]")) { any ||= !n.hidden; n = n.nextElementSibling; } h.hidden = !any; });
    });
    const count = () => { const n = rows.filter(r => $('[name$=".Price"]', r).value.trim()).length; $("[data-dolu]").textContent = n ? `${n} fiyat yazıldı` : ""; };
    $(".giris").addEventListener("input", count);
    $(".giris").addEventListener("keydown", e => {
      if (e.key !== "Enter" || !e.target.name?.endsWith(".Price")) return;
      e.preventDefault();
      const open = rows.filter(r => !r.hidden), next = open[open.indexOf(e.target.closest("[data-satir]")) + 1];
      next && $('[name$=".Price"]', next).focus();
    });
    count();
  }
  const receipt = $("[data-fis]");
  receipt?.addEventListener("change", () => { $(".btn", receipt).firstChild.textContent = "Fiş okunuyor…"; receipt.submit(); });

  $$("form[data-auto]").forEach(f => f.addEventListener("change", () => f.submit()));

  $$("form[data-confirm]").forEach(f => f.addEventListener("submit", e => {
    if (!confirm(f.dataset.confirm)) e.preventDefault();
  }));

  const dialog = $("#pencere");
  $$("[data-pencere]").forEach(b => b.addEventListener("click", async () => {
    const body = $("[data-body]", dialog);
    body.innerHTML = "<p>Yükleniyor…</p>";
    dialog.showModal();
    try {
      const res = await fetch(b.dataset.pencere);
      body.innerHTML = res.ok ? await res.text()
        : res.status === 429 ? "<p>Çok sık istek yapıldı. Bir dakika sonra tekrar dene.</p>"
        : "<p>Bilgi alınamadı. Tekrar dene.</p>";
    } catch {
      body.innerHTML = "<p>Bağlantı kurulamadı. İnternetini kontrol edip tekrar dene.</p>";
    }
  }));

  dialog?.addEventListener("change", e => {
    if (!e.target.matches("[data-birim-sec]")) return;
    const box = $("[data-miktar-kutu]", dialog);
    box.hidden = e.target.value === "tarti";
    $("input", box).value = ({ g: 500, ml: 1000 })[e.target.value] ?? 1;
  });
  dialog?.addEventListener("click", e => { if (e.target === dialog) dialog.close(); });

  const shop = $("[data-shop]");
  if (shop) {
    const key = "alisveris-" + shop.dataset.shop;
    let done = [];
    try { done = JSON.parse(localStorage.getItem(key)) || []; } catch { }
    const all = $$("input", shop), bar = $("[data-ilerleme]");
    const progress = () => {
      const n = all.filter(i => i.checked).length;
      $("span", bar).textContent = n === all.length ? "Liste tamam" : `${n} / ${all.length} alındı`;
      $("i", bar).style.width = n / all.length * 100 + "%";
    };
    all.forEach(i => {
      i.checked = done.includes(i.value);
      i.addEventListener("change", () => {
        try { localStorage.setItem(key, JSON.stringify($$("input:checked", shop).map(x => x.value))); } catch { }
        progress();
      });
    });
    progress();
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
