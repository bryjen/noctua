(function() {
    function formatY(v) {
        if (v === undefined || isNaN(v)) return '';
        if (v >= 1000000) return '$' + (v / 1000000).toFixed(1) + 'M';
        if (v >= 1000) return '$' + (v / 1000).toFixed(0) + 'K';
        return '$' + v;
    }

    function updatePanel(idx) {
        if (idx === undefined) idx = moneyIn.length - 1;
        const inVal = moneyIn[idx];
        const outVal = moneyOut[idx];
        const net = inVal - outVal;
        const formatted = net.toLocaleString("en-US", {minimumFractionDigits: 2});
        const parts = formatted.split('.');

        document.getElementById("value").innerText = "$" + (parts[0] || "0");
        document.getElementById("cents").innerText = "." + (parts[1] || "00");
        document.getElementById("in").innerText = inVal.toLocaleString("en-US", {style:"currency", currency:"USD"});
        document.getElementById("out").innerText = "-" + outVal.toLocaleString("en-US", {style:"currency", currency:"USD"});
    }

    const labels = ["Mar 1","Mar 2","Mar 3","Mar 4","Mar 5","Mar 6","Mar 7","Mar 8","Mar 9"];
    const moneyIn = [0, 2500000, 2520000, 2550000, 2580000, 2600000, 2650000, 2750000, 2866969.87];
    const moneyOut = [140000, 145000, 150000, 160000, 250000, 320000, 380000, 410000, 449655.52];
    
    const curveSmoothing = 0.15;
    
    const chartEl = document.getElementById("chart");
    const existing = echarts.getInstanceByDom(chartEl);
    if (existing) existing.dispose();
    const chart = echarts.init(chartEl);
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
                name: "Money In",
                type: "line",
                smooth: curveSmoothing,
                symbol: "circle",
                symbolSize: 8,
                showSymbol: false,
                data: moneyIn,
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
                name: "Money Out",
                type: "line",
                smooth: curveSmoothing,
                symbol: "circle",
                symbolSize: 8,
                showSymbol: false,
                data: moneyOut,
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
                        { name: "Money In", markLine: { data: [{ yAxis: moneyIn[xIndex] }], animation: false } },
                        { name: "Money Out", markLine: { data: [{ yAxis: moneyOut[xIndex] }], animation: false } }
                    ]
                });
            }
        }
    });

    chart.getZr().on('globalout', () => {
        updatePanel();
        chart.setOption({
            series: [
                { name: "Money In", markLine: { data: [] } },
                { name: "Money Out", markLine: { data: [] } }
            ]
        });
    });

    updatePanel();
    window.addEventListener("resize", () => chart.resize());
})();
