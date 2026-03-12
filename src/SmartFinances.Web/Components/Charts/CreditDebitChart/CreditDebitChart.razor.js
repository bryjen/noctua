function formatY(v) {
    if (v === undefined || isNaN(v)) return '';
    if (v >= 1000000) return '$' + (v / 1000000).toFixed(1) + 'M';
    if (v >= 1000) return '$' + (v / 1000).toFixed(0) + 'K';
    return '$' + v;
}

function buildSeries(name, data, color, dashedColor) {
    return {
        name,
        type: "line",
        smooth: 0.15,
        symbol: "circle",
        symbolSize: 8,
        showSymbol: false,
        data,
        lineStyle: { color, width: 2 },
        itemStyle: { color, borderColor: "#0f1214", borderWidth: 2 },
        markLine: {
            silent: true,
            symbol: 'none',
            label: { show: true, position: 'start', formatter: p => formatY(p.value), color, fontWeight: 'bold', padding: [0, 0, 0, -90] },
            lineStyle: { type: 'dashed', color: dashedColor, width: 1 },
            data: []
        }
    };
}

function buildOption(state, animate) {
    const series = [];
    if (state.credit)  series.push(buildSeries("Outflow",  state.credit,  "#cd725c", "rgba(255,92,138,0.4)"));
    if (state.debit) series.push(buildSeries("Inflow", state.debit, "#69926a", "rgba(127,209,163,0.4)"));

    return {
        animation: animate,
        animationDuration: 1000,
        animationEasing: 'cubicOut',
        grid: { left: 100, right: 20, top: 40, bottom: 40 },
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
        series
    };
}

export function init(chartEl, data) {
    const state = {
        labels: data.labels ?? [],
        debit:  data.debit  ?? null,
        credit: data.credit ?? null,
        defaultLabel: data.defaultLabel ?? "Net change",
    };

    const entryTargets = Array.from(document.querySelectorAll(".chart-improvement-animate"));
    const prefersReducedMotion = window.matchMedia?.("(prefers-reduced-motion: reduce)").matches ?? false;

    function playEntryAnimation() {
        if (!entryTargets.length) return;
        const reveal = () => entryTargets.forEach(el => el.classList.add("is-visible"));
        prefersReducedMotion ? reveal() : requestAnimationFrame(() => reveal());
    }

    function updatePanel(idx) {
        const len = (state.debit ?? state.credit ?? []).length;
        const isHover = idx !== undefined;
        if (!isHover) idx = len - 1;

        const inflowVal  = state.debit  ? state.debit[idx]  : null;
        const outflowVal = state.credit ? state.credit[idx] : null;
        const net = (inflowVal ?? 0) - (outflowVal ?? 0);
        const formatted = Math.abs(net).toLocaleString("en-US", { minimumFractionDigits: 2 });
        const parts = formatted.split('.');

        const netColor = document.getElementById("net-color");
        if (netColor) netColor.className = "font-mono " + (net > 0 ? "text-income" : net < 0 ? "text-expense" : "text-muted-foreground");

        const labelEl = document.getElementById("label");
        if (labelEl) labelEl.innerText = isHover ? state.labels[idx] : state.defaultLabel;

        const valueEl = document.getElementById("value");
        if (valueEl) valueEl.innerText = (net < 0 ? "-$" : "$") + (parts[0] || "0");

        const centsEl = document.getElementById("cents");
        if (centsEl) centsEl.innerText = "." + (parts[1] || "00");

        const inEl = document.getElementById("in");
        if (inEl) inEl.innerText = inflowVal != null
            ? inflowVal.toLocaleString("en-US", { style: "currency", currency: "USD" })
            : "—";

        const outEl = document.getElementById("out");
        if (outEl) outEl.innerText = outflowVal != null
            ? outflowVal.toLocaleString("en-US", { style: "currency", currency: "USD" })
            : "—";
    }

    const chart = echarts.init(chartEl);
    chart.setOption(buildOption(state, true));

    chart.getZr().on('mousemove', params => {
        const pointInPixel = [params.offsetX, params.offsetY];
        if (chart.containPixel('grid', pointInPixel)) {
            const xIndex = chart.convertFromPixel({ seriesIndex: 0 }, pointInPixel)[0];
            if (xIndex >= 0 && xIndex < state.labels.length) {
                updatePanel(xIndex);
                const seriesUpdate = [];
                if (state.credit)  seriesUpdate.push({ name: "Outflow",  markLine: { data: [{ yAxis: state.credit[xIndex]  }], animation: false } });
                if (state.debit) seriesUpdate.push({ name: "Inflow", markLine: { data: [{ yAxis: state.debit[xIndex] }], animation: false } });
                chart.setOption({ series: seriesUpdate });
            }
        }
    });

    chart.getZr().on('globalout', () => {
        updatePanel();
        const seriesClear = [];
        if (state.credit)  seriesClear.push({ name: "Outflow",  markLine: { data: [] } });
        if (state.debit) seriesClear.push({ name: "Inflow", markLine: { data: [] } });
        chart.setOption({ series: seriesClear });
    });

    updatePanel();
    playEntryAnimation();

    const ro = new ResizeObserver(() => chart.resize());
    ro.observe(chartEl);
    chart.__ro = ro;
    chart.__state = state;
    chart.__updatePanel = updatePanel;

    return chart;
}

export function update(chart, data) {
    chart.__state.labels = data.labels ?? [];
    chart.__state.debit  = data.debit  ?? null;
    chart.__state.credit = data.credit ?? null;
    chart.__state.defaultLabel = data.defaultLabel ?? "Net change";

    chart.setOption(buildOption(chart.__state, false), { notMerge: true });
    chart.__updatePanel();
}

export function dispose(chart) {
    if (chart.__ro) {
        chart.__ro.disconnect();
        chart.__ro = null;
    }
    chart.dispose();
}
