export function initBudgetScrollGradients(containerId, leftFadeId, rightFadeId) {
  const container = document.getElementById(containerId);
  const leftFade = document.getElementById(leftFadeId);
  const rightFade = document.getElementById(rightFadeId);
  if (!container || !leftFade || !rightFade) return null;

  const update = () => {
    const maxScroll = container.scrollWidth - container.clientWidth;
    const leftVisible = container.scrollLeft > 8;
    const rightVisible = container.scrollLeft < maxScroll - 8;

    leftFade.classList.toggle('opacity-0', !leftVisible);
    rightFade.classList.toggle('opacity-0', !rightVisible);
  };

  const onScroll = () => update();
  const onResize = () => update();

  container.addEventListener('scroll', onScroll, { passive: true });
  window.addEventListener('resize', onResize);

  update();

  return {
    update,
    dispose: () => {
      container.removeEventListener('scroll', onScroll);
      window.removeEventListener('resize', onResize);
    }
  };
}
