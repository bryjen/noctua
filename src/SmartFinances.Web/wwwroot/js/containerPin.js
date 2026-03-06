const instances = new Map();

function computeTranslate({ container, slot, panel, topOffset }) {
  const scrollY = window.scrollY || window.pageYOffset || 0;
  const containerTop = scrollY + container.getBoundingClientRect().top;
  const slotTop = scrollY + slot.getBoundingClientRect().top;

  const start = slotTop - topOffset;
  const max = Math.max(0, container.offsetHeight - panel.offsetHeight - (slotTop - containerTop));

  if (scrollY <= start) {
    return 0;
  }

  return Math.min(scrollY - start, max);
}

function apply(instance) {
  const { container, slot, panel, topOffset } = instance;
  if (!container || !slot || !panel) {
    return;
  }

  const translate = computeTranslate(instance);
  panel.style.transform = `translateY(${translate}px)`;
}

export function initContainerPin(key, containerId, slotId, panelId, topOffset = 80) {
  destroyContainerPin(key);

  const container = document.getElementById(containerId);
  const slot = document.getElementById(slotId);
  const panel = document.getElementById(panelId);

  if (!container || !slot || !panel) {
    return false;
  }

  const instance = {
    container,
    slot,
    panel,
    topOffset,
    rafId: 0,
    scrollHandler: null,
    resizeHandler: null,
    observer: null
  };

  panel.style.transform = 'translateY(0px)';

  instance.scrollHandler = () => {
    if (instance.rafId) {
      return;
    }

    instance.rafId = requestAnimationFrame(() => {
      instance.rafId = 0;
      apply(instance);
    });
  };

  instance.resizeHandler = () => apply(instance);

  window.addEventListener('scroll', instance.scrollHandler, { passive: true });
  window.addEventListener('resize', instance.resizeHandler, { passive: true });

  instance.observer = new ResizeObserver(() => apply(instance));
  instance.observer.observe(container);
  instance.observer.observe(panel);

  instances.set(key, instance);
  apply(instance);
  return true;
}

export function destroyContainerPin(key) {
  const instance = instances.get(key);
  if (!instance) {
    return;
  }

  window.removeEventListener('scroll', instance.scrollHandler);
  window.removeEventListener('resize', instance.resizeHandler);

  if (instance.observer) {
    instance.observer.disconnect();
  }

  if (instance.rafId) {
    cancelAnimationFrame(instance.rafId);
  }

  instance.panel.style.transform = '';
  instances.delete(key);
}
