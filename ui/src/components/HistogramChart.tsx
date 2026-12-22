import { useEffect, useRef } from 'react';
import type { HistogramData } from '../histogram';

interface HistogramChartProps {
  histogram: HistogramData | null;
  theme: 'light' | 'dark';
}

export function HistogramChart({
  histogram,
  theme,
}: HistogramChartProps) {
  const canvasRef = useRef<HTMLCanvasElement | null>(null);

  useEffect(() => {
    const canvas = canvasRef.current;
    if (!canvas || !histogram) return;
    const ctx = canvas.getContext('2d');
    if (!ctx) return;

    const dpr = Math.min(window.devicePixelRatio || 1, 2);
    const width = canvas.clientWidth || 260;
    const height = canvas.clientHeight || 112;
    canvas.width = Math.round(width * dpr);
    canvas.height = Math.round(height * dpr);
    ctx.scale(dpr, dpr);

    ctx.clearRect(0, 0, width, height);

    const isDark = theme === 'dark';
    const gridColor = isDark ? 'rgba(239, 243, 241, 0.08)' : 'rgba(17, 22, 20, 0.08)';
    const lumaFill = isDark ? 'rgba(239, 243, 241, 0.22)' : 'rgba(17, 22, 20, 0.16)';
    const lumaStroke = isDark ? 'rgba(239, 243, 241, 0.62)' : 'rgba(17, 22, 20, 0.56)';

    // Subtle quartile vertical guides
    ctx.strokeStyle = gridColor;
    ctx.lineWidth = 1;
    for (let q = 1; q <= 3; q++) {
      const gx = Math.round((width * q) / 4) + 0.5;
      ctx.beginPath();
      ctx.moveTo(gx, 4);
      ctx.lineTo(gx, height - 4);
      ctx.stroke();
    }

    const padTop = 8;
    const padBottom = 4;
    const plotH = height - padTop - padBottom;
    const maxVal = Math.max(1, histogram.maxCount);

    const drawCurve = (
      bins: Uint32Array,
      fillStyle: string,
      strokeStyle: string
    ) => {
      ctx.beginPath();
      ctx.moveTo(0, height - padBottom);
      for (let i = 0; i < 256; i++) {
        const x = (i / 255) * width;
        const norm = Math.min(1, bins[i] / maxVal);
        const y = height - padBottom - Math.pow(norm, 0.82) * plotH;
        ctx.lineTo(x, y);
      }
      ctx.lineTo(width, height - padBottom);
      ctx.closePath();
      ctx.fillStyle = fillStyle;
      ctx.fill();

      ctx.beginPath();
      for (let i = 0; i < 256; i++) {
        const x = (i / 255) * width;
        const norm = Math.min(1, bins[i] / maxVal);
        const y = height - padBottom - Math.pow(norm, 0.82) * plotH;
        if (i === 0) ctx.moveTo(x, y);
        else ctx.lineTo(x, y);
      }
      ctx.strokeStyle = strokeStyle;
      ctx.lineWidth = 1.15;
      ctx.stroke();
    };

    drawCurve(histogram.r, 'rgba(212, 82, 74, 0.14)', 'rgba(212, 82, 74, 0.68)');
    drawCurve(histogram.g, 'rgba(72, 138, 86, 0.15)', 'rgba(72, 138, 86, 0.72)');
    drawCurve(histogram.b, 'rgba(72, 120, 186, 0.14)', 'rgba(72, 120, 186, 0.68)');
    drawCurve(histogram.luma, lumaFill, lumaStroke);
  }, [histogram, theme]);

  return (
    <div className="histogram-block">
      <div className="histogram-canvas-wrap">
        <canvas
          ref={canvasRef}
          className="histogram-canvas"
          aria-label="Canlı RGB ve parlaklık histogramı"
        />
      </div>
      <div className="histogram-axis" aria-hidden="true">
        <span>0</span>
        <span>64</span>
        <span>128</span>
        <span>192</span>
        <span>255</span>
      </div>
      {histogram && (
        <div className="histogram-stats">
          <div className="hist-stat">
            <span className="hist-stat-label">Gri Ortalama</span>
            <span className="hist-stat-val">{histogram.meanLuma.toFixed(1)}</span>
          </div>
          <div className="hist-stat">
            <span className="hist-stat-label">Std. Sapma</span>
            <span className="hist-stat-val">{histogram.stdDevLuma.toFixed(1)}</span>
          </div>
        </div>
      )}
    </div>
  );
}
