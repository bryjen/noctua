const COLOR_KEYS = new Set(['color', 'borderColor', 'backgroundColor', 'shadowColor']);
const colorCache = new Map();

export function init(element) {
  if (!window.echarts) {
    throw new Error('ECharts runtime not found. Ensure echarts.min.js is loaded.');
  }

  const chart = window.echarts.init(element);
  const resizeObserver = new ResizeObserver(() => chart.resize());
  resizeObserver.observe(element);

  chart.__lineChartResizeObserver = resizeObserver;
  return chart;
}

export function setOption(chart, options) {
  const normalized = normalizeOptionColors(options);
  chart.setOption(normalized, { notMerge: true, lazyUpdate: false });
}

export function dispose(chart) {
  if (chart.__lineChartResizeObserver) {
    chart.__lineChartResizeObserver.disconnect();
    chart.__lineChartResizeObserver = null;
  }

  chart.dispose();
}

function normalizeOptionColors(option) {
  const clone = structuredClone(option);
  walkAndResolveColors(clone);
  return clone;
}

function walkAndResolveColors(value) {
  if (Array.isArray(value)) {
    for (const item of value) {
      walkAndResolveColors(item);
    }
    return;
  }

  if (!value || typeof value !== 'object') {
    return;
  }

  for (const [key, current] of Object.entries(value)) {
    if (typeof current === 'string' && COLOR_KEYS.has(key)) {
      value[key] = resolveCssColor(current);
      continue;
    }

    walkAndResolveColors(current);
  }
}

function resolveCssColor(input) {
  if (typeof input !== 'string' || input.length === 0) {
    return input;
  }

  if (colorCache.has(input)) {
    return colorCache.get(input);
  }

  const probe = document.createElement('span');
  probe.style.color = input;
  probe.style.position = 'fixed';
  probe.style.left = '-9999px';
  probe.style.top = '-9999px';
  document.body.appendChild(probe);

  const resolved = getComputedStyle(probe).color;
  probe.remove();

  const normalized = resolved && resolved !== 'rgba(0, 0, 0, 0)' ? resolved : input;
  colorCache.set(input, normalized);
  return normalized;
}
