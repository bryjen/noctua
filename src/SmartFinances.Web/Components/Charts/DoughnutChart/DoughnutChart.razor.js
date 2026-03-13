const charts = new Map();
const colorCache = new Map();
const chartState = new Map(); // Track selected item per chart

window.DoughnutChart = {
  init(chartId, element, dotnetRef) {
    if (!window.echarts) {
      throw new Error('ECharts not loaded');
    }
    const chart = window.echarts.init(element);
    const ro = new ResizeObserver(() => chart.resize());
    ro.observe(element);
    chart.__ro = ro;
    chart.__dotnetRef = dotnetRef;

    // Track click-based selection with toggle logic
    chart.on('click', (params) => {
      if (params.seriesType !== 'pie') return;

      const dataIndex = params.dataIndex;
      const name = params.name;
      const currentSelected = chartState.get(chartId);

      // If clicking the already selected item, deselect it
      if (currentSelected === dataIndex) {
        chartState.delete(chartId);
        chart.dispatchAction({ type: 'pieUnselect', seriesIndex: 0, dataIndex });
        if (dotnetRef) {
          dotnetRef.invokeMethodAsync('OnSelectionEvent', -1, '');
        }
      } else {
        // Select the new item
        chartState.set(chartId, dataIndex);
        chart.dispatchAction({ type: 'pieSelect', seriesIndex: 0, dataIndex });
        if (dotnetRef) {
          dotnetRef.invokeMethodAsync('OnSelectionEvent', dataIndex, name);
        }
      }
    });

    charts.set(chartId, chart);
  },

  setOption(chartId, option) {
    const chart = charts.get(chartId);
    if (!chart) return;

    const normalized = normalizeColors(option);
    chart.setOption(normalized, false);
  },

  dispose(chartId) {
    const chart = charts.get(chartId);
    if (!chart) return;

    if (chart.__ro) {
      chart.__ro.disconnect();
      chart.__ro = null;
    }
    if (chart.__dotnetRef) {
      chart.__dotnetRef = null;
    }
    chart.dispose();
    charts.delete(chartId);
    chartState.delete(chartId);
  }
};

function normalizeColors(obj) {
  if (!obj || typeof obj !== 'object') return obj;

  if (Array.isArray(obj)) {
    return obj.map(normalizeColors);
  }

  const result = {};
  for (const [key, value] of Object.entries(obj)) {
    if ((key === 'color' || key === 'backgroundColor' || key === 'borderColor' || key === 'shadowColor') && typeof value === 'string') {
      result[key] = resolveColor(value);
    } else if (typeof value === 'object') {
      result[key] = normalizeColors(value);
    } else {
      result[key] = value;
    }
  }
  return result;
}

function resolveColor(color) {
  if (!color || typeof color !== 'string') return color;

  if (colorCache.has(color)) return colorCache.get(color);

  if (color.startsWith('var(')) {
    const varName = color.slice(4, -1);
    const resolved = getComputedStyle(document.documentElement).getPropertyValue(varName).trim();
    if (resolved) {
      const result = resolveColor(resolved);
      colorCache.set(color, result);
      return result;
    }
  }

  const el = document.createElement('div');
  el.style.color = color;
  document.body.appendChild(el);
  const computed = getComputedStyle(el).color;
  el.remove();

  colorCache.set(color, computed);
  return computed;
}

