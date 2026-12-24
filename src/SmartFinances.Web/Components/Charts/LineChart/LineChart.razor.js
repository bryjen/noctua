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

export function setOption(chart, options, hoverPanel) {
  const normalized = normalizeOptionColors(options);
  chart.setOption(normalized, { notMerge: true, lazyUpdate: false });
  configureHover(chart, normalized, hoverPanel);
}

export function dispose(chart) {
  if (chart.__lineChartResizeObserver) {
    chart.__lineChartResizeObserver.disconnect();
    chart.__lineChartResizeObserver = null;
  }

  if (chart.__lineChartHoverHandlers) {
    chart.getZr().off('mousemove', chart.__lineChartHoverHandlers.onMove);
    chart.getZr().off('globalout', chart.__lineChartHoverHandlers.onOut);
    chart.__lineChartHoverHandlers = null;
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

function configureHover(chart, options, hoverPanel) {
  if (!hoverPanel) {
    if (chart.__lineChartHoverHandlers) {
      chart.getZr().off('mousemove', chart.__lineChartHoverHandlers.onMove);
      chart.getZr().off('globalout', chart.__lineChartHoverHandlers.onOut);
      chart.__lineChartHoverHandlers = null;
    }
    chart.__lineChartHoverState = null;
    return;
  }

  const seriesIndex = Number.isFinite(hoverPanel.seriesIndex) ? hoverPanel.seriesIndex : 0;
  const series = options?.series?.[seriesIndex];
  const labels = Array.isArray(options?.xAxis?.data) ? options.xAxis.data : [];
  const data = Array.isArray(series?.data) ? series.data : [];
  const seriesName = series?.name ?? "Series";
  const seriesColor = series?.lineStyle?.color ?? series?.itemStyle?.color ?? "#7fa77f";

  chart.__lineChartHoverState = {
    labels,
    data,
    seriesName,
    seriesColor,
    defaultLabel: hoverPanel.defaultLabel ?? "",
    ids: {
      labelId: hoverPanel.labelId ?? "",
      valueId: hoverPanel.valueId ?? "",
      centsId: hoverPanel.centsId ?? "",
      colorId: hoverPanel.colorId ?? "",
      startId: hoverPanel.startId ?? "",
      endId: hoverPanel.endId ?? "",
      deltaId: hoverPanel.deltaId ?? ""
    }
  };

  if (!chart.__lineChartHoverHandlers) {
    const onMove = params => {
      const state = chart.__lineChartHoverState;
      if (!state || !state.data.length) return;

      const pointInPixel = [params.offsetX, params.offsetY];
      if (chart.containPixel('grid', pointInPixel)) {
        const xIndex = chart.convertFromPixel({ seriesIndex: 0 }, pointInPixel)[0];
        if (xIndex >= 0 && xIndex < state.labels.length) {
          updatePanel(state, xIndex, true);
          const markLine = buildMarkLine(state.seriesColor, state.data[xIndex]);
          chart.setOption({ series: [{ name: state.seriesName, markLine }], animation: false });
        }
      }
    };

    const onOut = () => {
      const state = chart.__lineChartHoverState;
      if (!state || !state.data.length) return;
      updatePanel(state);
      chart.setOption({ series: [{ name: state.seriesName, markLine: { data: [], animation: false } }], animation: false });
    };

    chart.__lineChartHoverHandlers = { onMove, onOut };
    chart.getZr().on('mousemove', onMove);
    chart.getZr().on('globalout', onOut);
  }

  updatePanel(chart.__lineChartHoverState);
}

function buildMarkLine(color, value) {
  return {
    silent: true,
    symbol: 'none',
    animation: false,
    label: {
      show: true,
      position: 'start',
      formatter: p => formatY(p.value),
      color: color,
      fontWeight: 'bold',
      padding: [0, 0, 0, -90]
    },
    lineStyle: { type: 'dashed', color: color, width: 1 },
    data: [{ yAxis: value }]
  };
}

function formatY(v) {
  if (v === undefined || isNaN(v)) return '';
  const abs = Math.abs(v);
  if (abs >= 1000000) return '$' + (v / 1000000).toFixed(1) + 'M';
  if (abs >= 1000) return '$' + (v / 1000).toFixed(0) + 'K';
  return '$' + v;
}

function updatePanel(state, idx, isHover) {
  const len = state.data.length;
  if (!len) return;
  const hover = idx !== undefined;
  if (!hover) idx = len - 1;

  const value = state.data[idx];
  if (value === undefined || value === null || isNaN(value)) return;

  const formatted = Math.abs(value).toLocaleString("en-US", { minimumFractionDigits: 2 });
  const parts = formatted.split('.');

  if (state.ids.colorId) {
    const colorEl = document.getElementById(state.ids.colorId);
    if (colorEl) {
      const colorClass = value > 0 ? "text-income" : value < 0 ? "text-expense" : "text-muted-foreground";
      colorEl.className = "flex items-baseline gap-1 font-mono mb-3 " + colorClass;
    }
  }

  if (state.ids.labelId) {
    const labelEl = document.getElementById(state.ids.labelId);
    if (labelEl) labelEl.innerText = hover ? (state.labels[idx] ?? "") : state.defaultLabel;
  }

  if (state.ids.valueId) {
    const valueEl = document.getElementById(state.ids.valueId);
    if (valueEl) valueEl.innerText = (value < 0 ? "-$" : "$") + (parts[0] || "0");
  }

  if (state.ids.centsId) {
    const centsEl = document.getElementById(state.ids.centsId);
    if (centsEl) centsEl.innerText = "." + (parts[1] || "00");
  }

  const startVal = state.data[0];
  const endVal = value;
  const delta = endVal - startVal;

  if (state.ids.startId) {
    const startEl = document.getElementById(state.ids.startId);
    if (startEl) startEl.innerText = formatCurrency(startVal);
  }

  if (state.ids.endId) {
    const endEl = document.getElementById(state.ids.endId);
    if (endEl) endEl.innerText = formatCurrency(endVal);
  }

  if (state.ids.deltaId) {
    const deltaEl = document.getElementById(state.ids.deltaId);
    if (deltaEl) deltaEl.innerText = formatDelta(delta);
    if (deltaEl) {
      const colorClass = delta > 0 ? "text-income" : delta < 0 ? "text-expense" : "text-muted-foreground";
      deltaEl.className = "text-xs font-mono " + colorClass;
    }
  }
}

function formatCurrency(value) {
  if (value === undefined || value === null || isNaN(value)) return "—";
  return value.toLocaleString("en-US", { style: "currency", currency: "USD" });
}

function formatDelta(value) {
  if (value === undefined || value === null || isNaN(value)) return "—";
  const abs = Math.abs(value).toLocaleString("en-US", { style: "currency", currency: "USD" });
  return (value >= 0 ? "+" : "-") + abs.replace('-', '');
}
