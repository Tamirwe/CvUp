const predef = require("./tools/predef");
const meta = require("./tools/meta");
const EMA = require("./tools/EMA");
const { du } = require("./tools/graphics");

class ScalpingNextCandleProjection {
    init() {
        const p = this.props.period;

        // 4 conditional state trackers (each tracks body, upperWick, lowerWick)
        this.stats = {
            greenAfterGreen: { body: EMA(p), upper: EMA(p), lower: EMA(p), count: 0 },
            redAfterGreen:   { body: EMA(p), upper: EMA(p), lower: EMA(p), count: 0 },
            greenAfterRed:   { body: EMA(p), upper: EMA(p), lower: EMA(p), count: 0 },
            redAfterRed:     { body: EMA(p), upper: EMA(p), lower: EMA(p), count: 0 }
        };

        this.overlapEma = EMA(p);
        this.snapshot = null;
        this.lastBarIndex = null;
    }

    updateBucket(bucket, body, upper, lower) {
        bucket.count += 1;
        return {
            body: bucket.body(body),
            upper: bucket.upper(upper),
            lower: bucket.lower(lower),
            count: bucket.count
        };
    }

    map(d, i, history) {
        const prior = history.prior();
        const idx = d.index();

        // Only update historical EMAs on completed bars so live ticks don't distort stats
        if (!d.isLast() && prior) {
            const isGreen = d.close() >= d.open();
            const priorWasGreen = prior.close() >= prior.open();

            const body = Math.abs(d.close() - d.open());
            const upperWick = d.high() - Math.max(d.open(), d.close());
            const lowerWick = Math.min(d.open(), d.close()) - d.low();

            const overlapHigh = Math.min(d.high(), prior.high());
            const overlapLow = Math.max(d.low(), prior.low());
            const overlap = Math.max(0, overlapHigh - overlapLow);
            const currentOverlapAvg = this.overlapEma(overlap);

            if (isGreen && priorWasGreen) {
                this.updateBucket(this.stats.greenAfterGreen, body, upperWick, lowerWick);
            } else if (!isGreen && priorWasGreen) {
                this.updateBucket(this.stats.redAfterGreen, body, upperWick, lowerWick);
            } else if (isGreen && !priorWasGreen) {
                this.updateBucket(this.stats.greenAfterRed, body, upperWick, lowerWick);
            } else {
                this.updateBucket(this.stats.redAfterRed, body, upperWick, lowerWick);
            }

            // Capture snapshot of the latest completed bar's regime
            this.snapshot = {
                priorWasGreen: isGreen,
                overlapAvg: currentOverlapAvg,
                gAfterG: {
                    body: this.stats.greenAfterGreen.body.avg(),
                    upper: this.stats.greenAfterGreen.upper.avg(),
                    lower: this.stats.greenAfterGreen.lower.avg(),
                    ready: this.stats.greenAfterGreen.count >= 2
                },
                rAfterG: {
                    body: this.stats.redAfterGreen.body.avg(),
                    upper: this.stats.redAfterGreen.upper.avg(),
                    lower: this.stats.redAfterGreen.lower.avg(),
                    ready: this.stats.redAfterGreen.count >= 2
                },
                gAfterR: {
                    body: this.stats.greenAfterRed.body.avg(),
                    upper: this.stats.greenAfterRed.upper.avg(),
                    lower: this.stats.greenAfterRed.lower.avg(),
                    ready: this.stats.greenAfterRed.count >= 2
                },
                rAfterR: {
                    body: this.stats.redAfterRed.body.avg(),
                    upper: this.stats.redAfterRed.upper.avg(),
                    lower: this.stats.redAfterRed.lower.avg(),
                    ready: this.stats.redAfterRed.count >= 2
                }
            };
        }

        if (d.isLast() && prior && this.snapshot && i >= this.props.minBars) {
            const s = this.snapshot;
            const projectedOpen = prior.close();

            // Select conditional stats based on whether the completed prior bar was Green or Red
            const greenProfile = s.priorWasGreen ? s.gAfterG : s.gAfterR;
            const redProfile   = s.priorWasGreen ? s.rAfterG : s.rAfterR;

            if (!greenProfile.ready || !redProfile.ready) {
                return;
            }

            // 1. Green (Bullish) Candle Geometry
            const greenClose = projectedOpen + greenProfile.body;
            const greenHigh  = greenClose + greenProfile.upper;
            // Blend historical lower sweep wick with overlap boundary
            const rawGreenLow = projectedOpen - greenProfile.lower;
            const overlapFloor = prior.high() - s.overlapAvg;
            const greenLow = Math.min(projectedOpen, (rawGreenLow + Math.max(prior.low(), overlapFloor)) / 2);

            // 2. Red (Bearish) Candle Geometry
            const redClose = projectedOpen - redProfile.body;
            const redLow   = redClose - redProfile.lower;
            // Blend historical upper sweep wick with overlap boundary
            const rawRedHigh = projectedOpen + redProfile.upper;
            const overlapCeiling = prior.low() + s.overlapAvg;
            const redHigh = Math.max(projectedOpen, (rawRedHigh + Math.min(prior.high(), overlapCeiling)) / 2);

            const greenX = idx + this.props.greenOffsetBars;
            const redX   = idx + this.props.redOffsetBars;

            return {
                graphics: {
                    items: [
                        {
                            tag: "Container",
                            key: "scalpProjectionContainer",
                            global: true,
                            children: [
                                // Green Wick
                                {
                                    tag: "LineSegments",
                                    key: "greenWick",
                                    lines: [{
                                        tag: "Line",
                                        a: { x: du(greenX), y: du(greenHigh) },
                                        b: { x: du(greenX), y: du(greenLow) }
                                    }],
                                    lineStyle: { lineWidth: 2, color: "#00e676" }
                                },
                                // Green Body
                                {
                                    tag: "LineSegments",
                                    key: "greenBody",
                                    lines: [{
                                        tag: "Line",
                                        a: { x: du(greenX), y: du(projectedOpen) },
                                        b: { x: du(greenX), y: du(greenClose) }
                                    }],
                                    lineStyle: { lineWidth: 10, color: "#00e676" }
                                },
                                // Red Wick
                                {
                                    tag: "LineSegments",
                                    key: "redWick",
                                    lines: [{
                                        tag: "Line",
                                        a: { x: du(redX), y: du(redHigh) },
                                        b: { x: du(redX), y: du(redLow) }
                                    }],
                                    lineStyle: { lineWidth: 2, color: "#ff5252" }
                                },
                                // Red Body
                                {
                                    tag: "LineSegments",
                                    key: "redBody",
                                    lines: [{
                                        tag: "Line",
                                        a: { x: du(redX), y: du(projectedOpen) },
                                        b: { x: du(redX), y: du(redClose) }
                                    }],
                                    lineStyle: { lineWidth: 10, color: "#ff5252" }
                                }
                            ]
                        }
                    ]
                }
            };
        }

        return;
    }
}

module.exports = {
    name: "scalpingNextCandleProjection",
    description: "5m Scalp Next Candle Projection (Conditional)",
    calculator: ScalpingNextCandleProjection,
    params: {
        period: predef.paramSpecs.period(6),
        minBars: predef.paramSpecs.number(20, 1, 5),
        greenOffsetBars: predef.paramSpecs.number(2, 1, 1),
        redOffsetBars: predef.paramSpecs.number(4, 1, 1)
    },
    inputType: meta.InputType.BARS,
    areaChoice: meta.AreaChoice.OVERLAY,
    tags: ["My Indicators", "Scalping"]
};
