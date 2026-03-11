function formatY(v) {
    if (v === undefined || isNaN(v)) return '';
    if (v >= 1000000) return '$' + (v / 1000000).toFixed(1) + 'M';
    if (v >= 1000) return '$' + (v / 1000).toFixed(0) + 'K';
    return '$' + v;
}

export function init(chartEl, data) {
    const labels = data.map(d => d.label);
    const debit  = data.map(d => d.debit);
    const credit = data.map(d => d.credit);

    const entryTargets = Array.from(document.querySelectorAll(".chart-improvement-animate"));
    const prefersReducedMotion = window.matchMedia?.("(prefers-reduced-motion: reduce)").matches ?? false;

    function playEntryAnimation() {
        if (!entryTargets.length) return;
        const reveal = () => entryTargets.forEach(el => el.classList.add("is-visible"));
        prefersReducedMotion ? reveal() : requestAnimationFrame(() => reveal());
    }

    function updatePanel(idx) {
        const isHover = idx !== undefined;
        if (!isHover) idx = debit.length - 1;
        const debitVal  = debit[idx];
        const creditVal = credit[idx];
        const net = debitVal - creditVal;
        const formatted = Math.abs(net).toLocaleString("en-US", { minimumFractionDigits: 2 });
        const parts = formatted.split('.');

        const netColor = document.getElementById("net-color");
        netColor.className = "font-mono " + (net > 0 ? "text-income" : net < 0 ? "text-expense" : "text-muted-foreground");

        document.getElementById("label").innerText  = isHover ? labels[idx] : "Net change — February";
        document.getElementById("value").innerText  = (net < 0 ? "-$" : "$") + (parts[0] || "0");
        document.getElementById("cents").innerText  = "." + (parts[1] || "00");
        document.getElementById("in").innerText     = debitVal.toLocaleString("en-US",  { style: "currency", currency: "USD" });
        document.getElementById("out").innerText    = creditVal.toLocaleString("en-US", { style: "currency", currency: "USD" });
    }

    const curveSmoothing = 0.15;
    const option = {
        animation: true,
        animationDuration: 1000,
        animationEasing: 'cubicOut',
        grid: { left: 100, right: 20, top: 40, bottom: 40 },
        tooltip: { trigger: "axis", showContent: false },
        xAxis: {
            type: "category",
            boundaryGap: false,
            data: labels,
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
        series: [
            {
                name: "Outflow",
                type: "line",
                smooth: curveSmoothing,
                symbol: "circle",
                symbolSize: 8,
                showSymbol: false,
                data: credit,
                lineStyle: { color: "#cd725c", width: 2 },
                itemStyle: { color: "#cd725c", borderColor: "#0f1214", borderWidth: 2 },
                markLine: {
                    silent: true,
                    symbol: 'none',
                    label: { show: true, position: 'start', formatter: p => formatY(p.value), color: "#cd725c", fontWeight: 'bold', padding: [0, 0, 0, -90] },
                    lineStyle: { type: 'dashed', color: 'rgba(255,92,138,0.4)', width: 1 },
                    data: []
                }
            },
            {
                name: "Inflow",
                type: "line",
                smooth: curveSmoothing,
                symbol: "circle",
                symbolSize: 8,
                showSymbol: false,
                data: debit,
                lineStyle: { color: "#69926a", width: 2 },
                itemStyle: { color: "#69926a", borderColor: "#0f1214", borderWidth: 2 },
                markLine: {
                    silent: true,
                    symbol: 'none',
                    label: { show: true, position: 'start', formatter: p => formatY(p.value), color: "#69926a", fontWeight: 'bold', padding: [0, 0, 0, -90] },
                    lineStyle: { type: 'dashed', color: 'rgba(127,209,163,0.4)', width: 1 },
                    data: []
                }
            }
        ]
    };

    const chart = echarts.init(chartEl);
    chart.setOption(option);

    chart.getZr().on('mousemove', params => {
        const pointInPixel = [params.offsetX, params.offsetY];
        if (chart.containPixel('grid', pointInPixel)) {
            const xIndex = chart.convertFromPixel({ seriesIndex: 0 }, pointInPixel)[0];
            if (xIndex >= 0 && xIndex < labels.length) {
                updatePanel(xIndex);
                chart.setOption({
                    series: [
                        { name: "Outflow",  markLine: { data: [{ yAxis: credit[xIndex]  }], animation: false } },
                        { name: "Inflow", markLine: { data: [{ yAxis: debit[xIndex] }], animation: false } }
                    ]
                });
            }
        }
    });

    chart.getZr().on('globalout', () => {
        updatePanel();
        chart.setOption({
            series: [
                { name: "Outflow",  markLine: { data: [] } },
                { name: "Inflow", markLine: { data: [] } }
            ]
        });
    });

    updatePanel();
    playEntryAnimation();

    const ro = new ResizeObserver(() => chart.resize());
    ro.observe(chartEl);
    chart.__ro = ro;

    return chart;
}

export function dispose(chart) {
    if (chart.__ro) {
        chart.__ro.disconnect();
        chart.__ro = null;
    }
    chart.dispose();
}
