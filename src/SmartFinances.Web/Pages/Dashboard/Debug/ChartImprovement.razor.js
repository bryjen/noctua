(function() {
    function formatY(v) {
        if (v === undefined || isNaN(v)) return '';
        if (v >= 1000000) return '$' + (v / 1000000).toFixed(1) + 'M';
        if (v >= 1000) return '$' + (v / 1000).toFixed(0) + 'K';
        return '$' + v;
    }

    function updatePanel(idx) {
        const isHover = idx !== undefined;
        if (!isHover) idx = debit.length - 1;
        const debitVal = debit[idx];
        const creditVal = credit[idx];
        const net = debitVal - creditVal;
        const formatted = Math.abs(net).toLocaleString("en-US", {minimumFractionDigits: 2});
        const parts = formatted.split('.');

        const netColor = document.getElementById("net-color");
        netColor.className = "font-mono " + (net > 0 ? "text-income" : net < 0 ? "text-expense" : "text-muted-foreground");

        document.getElementById("label").innerText = isHover ? labels[idx] : "Net change — February";
        document.getElementById("value").innerText = (net < 0 ? "-$" : "$") + (parts[0] || "0");
        document.getElementById("cents").innerText = "." + (parts[1] || "00");
        document.getElementById("in").innerText = debitVal.toLocaleString("en-US", {style:"currency", currency:"USD"});
        document.getElementById("out").innerText = creditVal.toLocaleString("en-US", {style:"currency", currency:"USD"});
    }

    // February 2025 — young professional, bi-weekly pay ($2,800 net on Feb 14 & Feb 28)
    // Both arrays are cumulative running totals over the month.
    const labels = [
        "Feb 1","Feb 2","Feb 3","Feb 4","Feb 5","Feb 6","Feb 7",
        "Feb 8","Feb 9","Feb 10","Feb 11","Feb 12","Feb 13","Feb 14",
        "Feb 15","Feb 16","Feb 17","Feb 18","Feb 19","Feb 20","Feb 21",
        "Feb 22","Feb 23","Feb 24","Feb 25","Feb 26","Feb 27","Feb 28"
    ];
    // Cumulative debits (spending): rent on day 1 is the big hit, then daily life
    const debit = [
        1285, 1285, 1363, 1382, 1409, 1417, 1469,
        1505, 1519, 1605, 1627, 1669, 1687, 1735,
        1829, 1829, 1853, 1915, 1923, 1974, 1996,
        2075, 2075, 2097, 2179, 2203, 2271, 2363
    ];
    // Cumulative credits (income): two paychecks — Feb 14 and Feb 28
    const credit = [
           0,    0,    0,    0,    0,    0,    0,
           0,    0,    0,    0,    0,    0, 2800,
        2800, 2800, 2800, 2800, 2800, 2800, 2800,
        2800, 2800, 2800, 2800, 2800, 2800, 5600
    ];
    
    const curveSmoothing = 0.15;
    
    const chartEl = document.getElementById("chart");
    const existing = echarts.getInstanceByDom(chartEl);
    if (existing) existing.dispose();
    const chart = echarts.init(chartEl);
    requestAnimationFrame(() => chart.resize());
    const option = {
        grid: { left: 100, right: 20, top: 40, bottom: 40 },
        tooltip: { trigger: "axis", showContent: false },
        xAxis: {
            type: "category",
            boundaryGap: false,
            data: labels,
            axisPointer: {
                show: true,
                type: 'line',
                lineStyle: { color: '#444', width: 1 }
            },
            axisLine: { show: false },
            axisTick: { show: false },
            axisLabel: { color: "#555", margin: 20 }
        },
        yAxis: {
            type: "value",
            splitLine: { lineStyle: { color: '#1a1d21' } },
            axisLabel: { color: "#333", formatter: (v) => formatY(v) },
            axisPointer: { show: false }
        },
        series: [
            {
                name: "Debit",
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
                    label: {
                        show: true,
                        position: 'start',
                        formatter: (p) => formatY(p.value),
                        color: "#69926a",
                        fontWeight: 'bold',
                        padding: [0, 0, 0, -90]
                    },
                    lineStyle: { type: 'dashed', color: 'rgba(127,209,163,0.4)', width: 1 },
                    data: []
                }
            },
            {
                name: "Credit",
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
                    label: {
                        show: true,
                        position: 'start',
                        formatter: (p) => formatY(p.value),
                        color: "#cd725c",
                        fontWeight: 'bold',
                        padding: [0, 0, 0, -90]
                    },
                    lineStyle: { type: 'dashed', color: 'rgba(255,92,138,0.4)', width: 1 },
                    data: []
                }
            }
        ]
    };

    chart.setOption(option);

    chart.getZr().on('mousemove', (params) => {
        const pointInPixel = [params.offsetX, params.offsetY];
        if (chart.containPixel('grid', pointInPixel)) {
            const xIndex = chart.convertFromPixel({ seriesIndex: 0 }, pointInPixel)[0];
            if (xIndex >= 0 && xIndex < labels.length) {
                updatePanel(xIndex);
                chart.setOption({
                    series: [
                        { name: "Debit",  markLine: { data: [{ yAxis: debit[xIndex]  }], animation: false } },
                        { name: "Credit", markLine: { data: [{ yAxis: credit[xIndex] }], animation: false } }
                    ]
                });
            }
        }
    });

    chart.getZr().on('globalout', () => {
        updatePanel();
        chart.setOption({
            series: [
                { name: "Debit",  markLine: { data: [] } },
                { name: "Credit", markLine: { data: [] } }
            ]
        });
    });

    updatePanel();
    const ro = new ResizeObserver(() => chart.resize());
    ro.observe(chartEl);
})();
