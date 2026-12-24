const BALANCE_LINE_COLOR = "#9ca3af";
const BALANCE_AREA_COLOR = "rgba(156, 163, 175, 0.16)";
const BALANCE_MARKLINE_COLOR = "rgba(156, 163, 175, 0.5)";

function formatY(v) {
    if (v === undefined || isNaN(v)) return '';
    if (v >= 1000000) return '$' + (v / 1000000).toFixed(1) + 'M';
    if (v >= 1000) return '$' + (v / 1000).toFixed(0) + 'K';
    return '$' + v;
}

function buildSeries(data, dashedColor, { lineColor = BALANCE_LINE_COLOR, areaColor = BALANCE_AREA_COLOR, showPoints = false } = {}) {
    return {
        name: "Balance",
        type: "line",
        smooth: 0.15,
        symbol: "circle",
        symbolSize: 8,
        showSymbol: showPoints,
        connectNulls: false,
        data,
        lineStyle: { width: 2, color: lineColor },
        itemStyle: { color: lineColor, borderColor: "#0f1214", borderWidth: 2 },
        areaStyle: { color: areaColor },
        markLine: {
            silent: true,
            symbol: 'none',
            label: {
                show: true,
                position: 'start',
                formatter: p => formatY(p.value),
                color: dashedColor, fontWeight: 'bold',
                padding: [0, 0, 0, -90]
            },
            lineStyle: { type: 'dashed', color: dashedColor, width: 1 },
            data: []
        }
    };
}

function buildSegmentsFromValues(values, positiveColor, negativeColor) {
    const segments = [];
    let current = null;

    for (let i = 0; i < values.length; i += 1) {
        const value = values[i];
        if (value === undefined || value === null || isNaN(value)) {
            if (current) {
                current.endIndex = i - 1;
                segments.push(current);
                current = null;
            }
            continue;
        }

        const isPositive = value >= 0;
        const color = isPositive ? positiveColor : negativeColor;

        if (!current) {
            current = { startIndex: i, endIndex: i, color };
            continue;
        }

        if (current.color !== color) {
            current.endIndex = i - 1;
            segments.push(current);
            current = { startIndex: i, endIndex: i, color };
        } else {
            current.endIndex = i;
        }
    }

    if (current) segments.push(current);
    return segments;
}

function resolveDashColor(color, positiveDash, negativeDash, positiveColor, negativeColor) {
    if (color === positiveColor) return positiveDash;
    if (color === negativeColor) return negativeDash;
    return color;
}

function buildVisualMapPieces(segments) {
    if (!segments.length) return [];
    const sorted = [...segments].sort((a, b) => a.startIndex - b.startIndex);
    const pieces = [];
    for (let i = 0; i < sorted.length; i += 1) {
        const segment = sorted[i];
        const prevEnd = i > 0 ? sorted[i - 1].endIndex : null;
        const piece = { lte: segment.endIndex, color: segment.areaColor ?? segment.color };
        if (prevEnd !== null) piece.gt = prevEnd;
        pieces.push(piece);
    }
    return pieces;
}

function sanitizeSeries(values) {
    return values.map(value =>
        value === undefined || value === null || isNaN(value) ? null : value
    );
}

function normalizeState(data) {
    const rawLabels = Array.isArray(data.labels) ? data.labels : [];
    const rawValues = Array.isArray(data.balance) ? data.balance : [];
    const rawSegments = Array.isArray(data.segments) ? data.segments : [];

    const length = Math.min(rawLabels.length, rawValues.length);
    const labels = [];
    const balance = [];
    const indexMap = new Map();

    for (let i = 0; i < length; i += 1) {
        const value = Number(rawValues[i]);
        if (value === undefined || value === null || isNaN(value)) continue;
        const label = rawLabels[i] ?? "";
        indexMap.set(i, labels.length);
        labels.push(label);
        balance.push(value);
    }

    const remappedSegments = rawSegments
        .map(segment => {
            const start = indexMap.get(segment.startIndex);
            const end = indexMap.get(segment.endIndex);
            if (start === undefined || end === undefined) return null;
            return {
                startIndex: Math.min(start, end),
                endIndex: Math.max(start, end),
                color: segment.color,
                areaColor: segment.areaColor
            };
        })
        .filter(Boolean);

    return {
        labels,
        balance,
        segments: remappedSegments
    };
}

function buildOption(state, animate) {
    const seriesData = sanitizeSeries(state.balance);
    const validCount = seriesData.filter(v => v !== null && v !== undefined).length;
    const hasValidData = validCount > 0;

    return {
        animation: animate,
        animationDuration: animate ? 400 : 0,
        animationEasing: 'cubicOut',
        grid: { left: 48, right: 16, top: 24, bottom: 24, containLabel: true },
        tooltip: { trigger: "axis", showContent: false },
        xAxis: {
            type: "category",
            boundaryGap: false,
            data: state.labels,
            axisPointer: { show: true, type: 'line', lineStyle: { color: '#444', width: 1 } },
            axisLine: { show: false },
            axisTick: { show: false },
            axisLabel: { color: "#555", margin: 20 }
        },
        yAxis: {
            type: "value",
            splitLine: { lineStyle: { color: '#1a1d21' } },
            axisLabel: { color: "#333", formatter: v => formatY(v) },
            axisPointer: { show: false }
        },
        series: hasValidData
            ? [buildSeries(seriesData, BALANCE_MARKLINE_COLOR, {
                lineColor: BALANCE_LINE_COLOR,
                areaColor: BALANCE_AREA_COLOR,
                showPoints: validCount < 2
            })]
            : []
    };
}

function whenChartSized(chartEl, callback) {
    if (chartEl.clientWidth > 0 && chartEl.clientHeight > 0) {
        callback();
        return;
    }
    requestAnimationFrame(() => whenChartSized(chartEl, callback));
}

export function init(chartEl, data) {
    const normalized = normalizeState(data);
    const state = {
        labels: normalized.labels,
        balance: normalized.balance,
        segments: normalized.segments,
        defaultLabel: data.defaultLabel ?? "Balance",
    };

    const entryTargets = Array.from(document.querySelectorAll(".chart-improvement-animate"));
    const prefersReducedMotion = window.matchMedia?.("(prefers-reduced-motion: reduce)").matches ?? false;

    function playEntryAnimation() {
        if (!entryTargets.length) return;
        const reveal = () => entryTargets.forEach(el => el.classList.add("is-visible"));
        prefersReducedMotion ? reveal() : requestAnimationFrame(() => reveal());
    }

    function updatePanel(idx) {
        const len = state.balance.length;
        const isHover = idx !== undefined;
        if (!isHover) idx = len - 1;

        const value = state.balance[idx];
        if (value === undefined || value === null || isNaN(value)) return;

        const formatted = Math.abs(value).toLocaleString("en-US", { minimumFractionDigits: 2 });
        const parts = formatted.split('.');

        const balanceColor = document.getElementById("balance-color");
        if (balanceColor) balanceColor.className = "flex items-baseline gap-1 font-mono mb-3 " + (value > 0 ? "text-income" : value < 0 ? "text-expense" : "text-muted-foreground");

        const labelEl = document.getElementById("balance-label");
        if (labelEl) labelEl.innerText = isHover ? state.labels[idx] : state.defaultLabel;

        const valueEl = document.getElementById("balance-value");
        if (valueEl) valueEl.innerText = (value < 0 ? "-$" : "$") + (parts[0] || "0");

        const centsEl = document.getElementById("balance-cents");
        if (centsEl) centsEl.innerText = "." + (parts[1] || "00");

        const startVal = state.balance[0];
        const endVal = value;
        const delta = endVal - startVal;

        const startEl = document.getElementById("balance-start");
        if (startEl) startEl.innerText = formatCurrency(startVal);

        const endEl = document.getElementById("balance-end");
        if (endEl) endEl.innerText = formatCurrency(endVal);

        const deltaEl = document.getElementById("balance-change");
        if (deltaEl) deltaEl.innerText = formatDelta(delta);
        if (deltaEl) deltaEl.className = "text-xs font-mono " + (delta > 0 ? "text-income" : delta < 0 ? "text-expense" : "text-muted-foreground");
    }

    const chart = echarts.init(chartEl);
    chart.__state = state;
    chart.__updatePanel = updatePanel;

    function wireEvents() {
        chart.getZr().on('mousemove', params => {
            const pointInPixel = [params.offsetX, params.offsetY];
            if (!chart.containPixel('grid', pointInPixel)) return;

            const xIndex = chart.convertFromPixel({ seriesIndex: 0 }, pointInPixel)[0];
            if (xIndex < 0 || xIndex >= state.labels.length) return;

            updatePanel(xIndex);
            const value = state.balance[xIndex];

            chart.setOption({
                series: [{
                    name: "Balance",
                    markLine: {
                        data: [{ yAxis: value }],
                        animation: false,
                        lineStyle: { color: BALANCE_MARKLINE_COLOR },
                        label: { color: BALANCE_LINE_COLOR }
                    }
                }],
                animation: false
            });
        });

        chart.getZr().on('globalout', () => {
            updatePanel();
            chart.setOption({ series: [{ name: "Balance", markLine: { data: [], animation: false } }], animation: false });
        });

        const ro = new ResizeObserver(() => chart.resize());
        ro.observe(chartEl);
        chart.__ro = ro;
    }

    function paint() {
        chart.resize();
        chart.setOption(buildOption(state, false));
        if (!chart.__wired) {
            chart.__wired = true;
            wireEvents();
        }
        updatePanel();
        playEntryAnimation();
    }

    whenChartSized(chartEl, paint);

    return chart;
}

export function update(chart, data) {
    const normalized = normalizeState(data);
    chart.__state.labels = normalized.labels;
    chart.__state.balance = normalized.balance;
    chart.__state.segments = normalized.segments;
    chart.__state.defaultLabel = data.defaultLabel ?? "Balance";

    const apply = () => {
        chart.resize();
        chart.setOption(buildOption(chart.__state, false), { notMerge: true });
        chart.__updatePanel();
    };

    if (chart.__wired) {
        apply();
    } else {
        whenChartSized(chart.getDom(), apply);
    }
}

export function dispose(chart) {
    if (chart.__ro) {
        chart.__ro.disconnect();
        chart.__ro = null;
    }
    chart.dispose();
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
