/* Karttan tarife geçerken yemeğin büyüyüp yerine oturması için iki sayfada aynı ada bağlanır. */
(() => {
  const id = url => new URL(url, location).pathname.match(/\/Recipes\/Details\/(\d+)/i)?.[1];
  const dish = recipe => {
    const boxes = [...document.querySelectorAll(`a[href$="/Recipes/Details/${recipe}"]`)]
      .map(a => a.closest(".card, .oge")?.querySelector(".foto, .tabak")).filter(Boolean);
    return boxes.find(b => { const r = b.getBoundingClientRect(); return r.bottom > 0 && r.top < innerHeight; });
  };
  const bind = async (e, url) => {
    const recipe = e.viewTransition && url && id(url), box = recipe && dish(recipe);
    if (!box) return;
    box.style.viewTransitionName = "yemek";
    await e.viewTransition.finished.catch(() => { });
    box.style.viewTransitionName = "";
  };
  addEventListener("pageswap", e => bind(e, e.activation?.entry?.url));
  addEventListener("pagereveal", e => { if (!id(location)) bind(e, navigation?.activation?.from?.url); });
})();
