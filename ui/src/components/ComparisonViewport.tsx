import { useEffect, useLayoutEffect, useRef, useState } from 'react';
import { computeHistogram, type HistogramData } from '../histogram';
import {
  ArrowLeftRight,
  Columns2,
  Download,
  Eye,
  Loader2,
  SlidersHorizontal,
  Upload,
  ZoomIn,
  ZoomOut,
} from 'lucide-react';

export type ViewMode = 'compare' | 'processed' | 'original' | 'split';

interface PixelProbe {
  x: number;
  y: number;
  r: number;
  g: number;
  b: number;
  hex: string;
}

interface ComparisonViewportProps {
  originalUrl: string | null;
  processedUrl: string | null;
  onHistogram: (histogram: HistogramData) => void;
  /** Giriş resmini kullanmayan ödevlerde karşılaştırma anlamsızdır. */
  canCompare: boolean;
  viewMode: ViewMode;
  onChangeViewMode: (mode: ViewMode) => void;
  splitPct: number;
  onChangeSplitPct: (pct: number, animate: boolean) => void;
  splitAnimate: boolean;
  zoom: number;
  onChangeZoom: (zoom: number) => void;
  imageName: string;
  algorithmName: string;
  durationMs: number;
  isLoading: boolean;
  children?: React.ReactNode;
  onDropFile: (file: File) => void;
  onTriggerFilePicker: () => void;
  onExportPng?: () => void;
}

interface Size {
  w: number;
  h: number;
}

/** C#'tan gelen resmi canvas'a çizer. Yeni istek gelirse eskisinin sonucu yok sayılır. */
function useCanvasImage(
  url: string | null,
  ref: React.RefObject<HTMLCanvasElement | null>,
  onDrawn?: (ctx: CanvasRenderingContext2D, size: Size) => void
): Size | null {
  const [size, setSize] = useState<Size | null>(null);
  const onDrawnRef = useRef(onDrawn);
  onDrawnRef.current = onDrawn;

  useEffect(() => {
    if (!url) return;
    let cancelled = false;
    const img = new Image();
    img.onload = () => {
      const canvas = ref.current;
      if (cancelled || !canvas) return;
      canvas.width = img.naturalWidth;
      canvas.height = img.naturalHeight;
      const ctx = canvas.getContext('2d', { willReadFrequently: true });
      if (!ctx) return;
      ctx.drawImage(img, 0, 0);
      const next = { w: canvas.width, h: canvas.height };
      setSize(next);
      onDrawnRef.current?.(ctx, next);
    };
    img.src = url;
    return () => {
      cancelled = true;
    };
  }, [url, ref]);

  return size;
}

function toHex(n: number): string {
  return n.toString(16).padStart(2, '0').toUpperCase();
}

export function ComparisonViewport({
  originalUrl,
  processedUrl,
  onHistogram,
  canCompare,
  viewMode: requestedMode,
  onChangeViewMode,
  splitPct,
  onChangeSplitPct,
  splitAnimate,
  zoom,
  onChangeZoom,
  imageName,
  algorithmName,
  durationMs,
  isLoading,
  children,
  onDropFile,
  onTriggerFilePicker,
  onExportPng,
}: ComparisonViewportProps) {
  const originalCanvasRef = useRef<HTMLCanvasElement | null>(null);
  const processedCanvasRef = useRef<HTMLCanvasElement | null>(null);
  const originalSize = useCanvasImage(originalUrl, originalCanvasRef);
  const processedSize = useCanvasImage(processedUrl, processedCanvasRef, (ctx, { w, h }) =>
    onHistogram(computeHistogram(ctx.getImageData(0, 0, w, h).data))
  );

  // Üst üste karşılaştırma yalnızca en-boy oranı aynıysa doğru; değilse yan yana gösterilir
  const sameShape =
    !originalSize ||
    !processedSize ||
    Math.abs(originalSize.w / originalSize.h / (processedSize.w / processedSize.h) - 1) < 0.03;
  const viewMode: ViewMode = !canCompare
    ? 'processed'
    : requestedMode === 'compare' && !sameShape
      ? 'split'
      : requestedMode;

  // Sahne boyutu: resim alana sığar (küçük resimler de büyütülür), sonra yakınlaştırma ile çarpılır
  const scrollRef = useRef<HTMLDivElement | null>(null);
  const [area, setArea] = useState<Size>({ w: 0, h: 0 });
  useLayoutEffect(() => {
    const el = scrollRef.current;
    if (!el) return;
    const measure = () => setArea({ w: el.offsetWidth - 50, h: el.offsetHeight - 50 });
    measure();
    const observer = new ResizeObserver(measure);
    observer.observe(el);
    return () => observer.disconnect();
  }, []);
  const fit = (size: Size | null, maxW: number): React.CSSProperties => {
    if (!size) return { width: 0, height: 0 };
    const scale = Math.min(maxW / size.w, area.h / size.h) * (zoom / 100);
    return {
      width: Math.max(1, Math.round(size.w * scale)),
      height: Math.max(1, Math.round(size.h * scale)),
      imageRendering: scale > 1.5 ? 'pixelated' : 'auto',
    };
  };
  const frameW = viewMode === 'split' ? (area.w - 2) / 2 : area.w;
  const processedStyle = fit(processedSize, frameW);
  // Karşılaştırmada iki resim tam üst üste gelmeli (mozaik gibi küçük sonuçlar dahil)
  const originalStyle =
    viewMode === 'compare'
      ? { ...fit(originalSize, frameW), width: processedStyle.width, height: processedStyle.height }
      : fit(originalSize, frameW);

  const stageRef = useRef<HTMLDivElement | null>(null);
  const draggingRef = useRef(false);
  const [dragActive, setDragActive] = useState(false);
  const [probe, setProbe] = useState<PixelProbe | null>(null);

  const updateFromPointer = (clientX: number, el: HTMLDivElement) => {
    const rect = el.getBoundingClientRect();
    if (rect.width <= 0) return;
    const pct = ((clientX - rect.left) / rect.width) * 100;
    onChangeSplitPct(Math.max(0, Math.min(100, pct)), false);
  };

  const handlePointerDown = (e: React.PointerEvent<HTMLDivElement>) => {
    if (viewMode !== 'compare') return;
    draggingRef.current = true;
    e.currentTarget.setPointerCapture(e.pointerId);
    updateFromPointer(e.clientX, e.currentTarget);
  };

  const handlePointerMove = (e: React.PointerEvent<HTMLDivElement>) => {
    const stage = stageRef.current;
    if (draggingRef.current && viewMode === 'compare' && stage) {
      updateFromPointer(e.clientX, stage);
    }

    // Farenin altındaki pikselin değeri (karşılaştırmada işlenmiş resimden)
    const original = originalCanvasRef.current;
    const overOriginal =
      viewMode === 'original' ||
      (viewMode === 'split' &&
        !!original &&
        e.clientX >= original.getBoundingClientRect().left &&
        e.clientX <= original.getBoundingClientRect().right);
    const canvas = overOriginal ? original : processedCanvasRef.current;
    if (!canvas || canvas.width === 0 || canvas.height === 0) return;
    const rect = canvas.getBoundingClientRect();
    if (
      e.clientX < rect.left ||
      e.clientX > rect.right ||
      e.clientY < rect.top ||
      e.clientY > rect.bottom
    ) {
      setProbe(null);
      return;
    }

    const px = Math.floor(((e.clientX - rect.left) / rect.width) * canvas.width);
    const py = Math.floor(((e.clientY - rect.top) / rect.height) * canvas.height);
    if (px < 0 || py < 0 || px >= canvas.width || py >= canvas.height) return;

    const ctx = canvas.getContext('2d', { willReadFrequently: true });
    if (!ctx) return;
    const data = ctx.getImageData(px, py, 1, 1).data;
    const r = data[0];
    const g = data[1];
    const b = data[2];
    setProbe({
      x: px,
      y: py,
      r,
      g,
      b,
      hex: `#${toHex(r)}${toHex(g)}${toHex(b)}`,
    });
  };

  const handlePointerUp = () => {
    draggingRef.current = false;
  };

  const handleDrop = (e: React.DragEvent<HTMLDivElement>) => {
    e.preventDefault();
    setDragActive(false);
    const file = e.dataTransfer.files?.[0];
    if (file) {
      onDropFile(file);
    }
  };

  const isSideBySide = viewMode === 'split';
  const isCompare = viewMode === 'compare';

  return (
    <section className="viewport-column" aria-label="Görüntü inceleme sahnesi">
      <div className="viewport-toolbar">
        <div
          className="segmented-tabs"
          role="tablist"
          aria-label="Görünüm modu"
        >
          <button
            type="button"
            role="tab"
            aria-selected={viewMode === 'compare'}
            disabled={!canCompare}
            className={`seg-tab${viewMode === 'compare' ? ' is-active' : ''}`}
            onClick={() => onChangeViewMode('compare')}
          >
            <ArrowLeftRight size={14} aria-hidden="true" />
            <span>Karşılaştır</span>
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={viewMode === 'processed'}
            className={`seg-tab${viewMode === 'processed' ? ' is-active' : ''}`}
            onClick={() => onChangeViewMode('processed')}
          >
            <SlidersHorizontal size={14} aria-hidden="true" />
            <span>İşlenmiş</span>
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={viewMode === 'original'}
            disabled={!canCompare}
            className={`seg-tab${viewMode === 'original' ? ' is-active' : ''}`}
            onClick={() => onChangeViewMode('original')}
          >
            <Eye size={14} aria-hidden="true" />
            <span>Orijinal</span>
          </button>
          <button
            type="button"
            role="tab"
            aria-selected={viewMode === 'split'}
            disabled={!canCompare}
            className={`seg-tab${viewMode === 'split' ? ' is-active' : ''}`}
            onClick={() => onChangeViewMode('split')}
          >
            <Columns2 size={14} aria-hidden="true" />
            <span>Yan Yana</span>
          </button>
        </div>

        <div className="viewport-tools-right">
          <div className="zoom-group" role="group" aria-label="Yakınlaştırma">
            <button
              type="button"
              className="tool-icon-btn"
              aria-label="Uzaklaştır"
              onClick={() => onChangeZoom(Math.max(50, zoom <= 200 ? zoom - 25 : zoom - 100))}
            >
              <ZoomOut size={15} aria-hidden="true" />
            </button>
            <button
              type="button"
              className="zoom-readout"
              title="Yakınlaştırmayı sıfırla"
              onClick={() => onChangeZoom(100)}
            >
              {zoom}%
            </button>
            <button
              type="button"
              className="tool-icon-btn"
              aria-label="Yakınlaştır"
              onClick={() => onChangeZoom(Math.min(800, zoom < 200 ? zoom + 25 : zoom + 100))}
            >
              <ZoomIn size={15} aria-hidden="true" />
            </button>
          </div>

          <button
            type="button"
            className="btn-secondary-inline"
            onClick={onTriggerFilePicker}
          >
            <Upload size={14} aria-hidden="true" />
            <span>Görsel Aç</span>
          </button>
          {onExportPng && (
            <button
              type="button"
              className="btn-secondary-inline"
              onClick={onExportPng}
            >
              <Download size={14} aria-hidden="true" />
              <span>Kaydet</span>
            </button>
          )}
        </div>
      </div>

      <div
        className={`canvas-stage-outer${dragActive ? ' is-drag-over' : ''}`}
        onDragOver={(e) => {
          e.preventDefault();
          setDragActive(true);
        }}
        onDragLeave={() => setDragActive(false)}
        onDrop={handleDrop}
      >
        <div
          ref={scrollRef}
          className="canvas-zoom-scroll"
          style={{ overflow: zoom > 100 ? 'auto' : 'hidden' }}
          onPointerLeave={() => setProbe(null)}
        >
          <div
            ref={stageRef}
            className={`comparison-stage${isCompare ? ' is-draggable' : ''}${
              isSideBySide ? ' is-side-by-side' : ''
            }`}
            onPointerDown={handlePointerDown}
            onPointerMove={handlePointerMove}
            onPointerUp={handlePointerUp}
            onPointerCancel={handlePointerUp}
          >
            {/* Processed Canvas Layer */}
            <div
              className={`stage-canvas-frame${
                viewMode === 'original' ? ' is-hidden-layer' : ''
              }`}
            >
              <canvas
                ref={processedCanvasRef}
                className="stage-canvas"
                style={processedStyle}
                aria-label={`İşlenmiş görüntü: ${algorithmName}`}
              />
              {isSideBySide && (
                <span className="stage-corner-caption">İşlenmiş · {algorithmName}</span>
              )}
            </div>

            {/* Original Canvas Layer (overlay clipped in compare mode, or side-by-side) */}
            <div
              className={`stage-canvas-frame${
                isCompare ? ' is-overlay-layer' : ''
              }${viewMode === 'processed' ? ' is-hidden-layer' : ''}`}
              style={
                isCompare
                  ? {
                      clipPath: `inset(0 ${100 - splitPct}% 0 0)`,
                      transition: splitAnimate
                        ? 'clip-path 360ms var(--ease-out)'
                        : 'none',
                    }
                  : undefined
              }
            >
              <canvas
                ref={originalCanvasRef}
                className="stage-canvas"
                style={originalStyle}
                aria-label={`Orijinal kaynak görüntü: ${imageName}`}
              />
              {isSideBySide && (
                <span className="stage-corner-caption">Orijinal</span>
              )}
            </div>

            {/* Compare mode captions & tactile draggable divider */}
            {isCompare && (
              <>
                <span
                  className="stage-corner-caption stage-caption-left"
                  style={{ opacity: splitPct > 14 ? 1 : 0 }}
                >
                  Orijinal
                </span>
                <span
                  className="stage-corner-caption stage-caption-right"
                  style={{ opacity: splitPct < 86 ? 1 : 0 }}
                >
                  {algorithmName}
                </span>

                <div
                  className={`comparison-handle${
                    splitPct <= 2 || splitPct >= 98 ? ' is-edge' : ''
                  }`}
                  role="slider"
                  tabIndex={0}
                  aria-label="Orijinal ve işlenmiş görüntüyü karşılaştır"
                  aria-valuemin={0}
                  aria-valuemax={100}
                  aria-valuenow={Math.round(splitPct)}
                  style={{
                    left: `clamp(22px, ${splitPct}%, calc(100% - 22px))`,
                    transition: splitAnimate
                      ? 'left 360ms var(--ease-out)'
                      : 'none',
                  }}
                  onKeyDown={(e) => {
                    if (e.key === 'ArrowLeft') {
                      e.preventDefault();
                      onChangeSplitPct(Math.max(0, splitPct - 6), true);
                    }
                    if (e.key === 'ArrowRight') {
                      e.preventDefault();
                      onChangeSplitPct(Math.min(100, splitPct + 6), true);
                    }
                  }}
                >
                  <div className="handle-line" />
                  <div className="handle-knob">
                    <ArrowLeftRight size={16} aria-hidden="true" />
                  </div>
                </div>
              </>
            )}

          </div>
        </div>

        {isLoading && (
          <div className="stage-busy" role="status">
            <Loader2 size={15} className="spin-icon" aria-hidden="true" />
            <span>C# çalışıyor...</span>
          </div>
        )}

        {dragActive && (
          <div className="drop-overlay">
            <Upload size={26} aria-hidden="true" />
            <span>Görseli sahneye bırakın (PNG, JPG, BMP, GIF, TIF)</span>
          </div>
        )}
      </div>

      {children}

      {/* Clean unboxed metadata strip with typographic separators */}
      <div className="viewport-meta-strip">
        <div className="meta-inline-group">
          <span className="meta-strong">{imageName}</span>
          <span className="meta-sep" aria-hidden="true">
            ·
          </span>
          <span className="meta-mono">
            {processedSize ? `${processedSize.w} × ${processedSize.h} px` : '—'}
          </span>
          <span className="meta-sep" aria-hidden="true">
            ·
          </span>
          <span className="meta-mono">{durationMs.toLocaleString('tr-TR')} ms</span>
        </div>

        <div className="meta-inline-group">
          {probe ? (
            <>
              <span
                className="probe-swatch"
                style={{ backgroundColor: probe.hex }}
                aria-hidden="true"
              />
              <span className="meta-mono">
                X:{probe.x} Y:{probe.y}
              </span>
              <span className="meta-sep" aria-hidden="true">
                ·
              </span>
              <span className="meta-mono">
                RGB({probe.r}, {probe.g}, {probe.b})
              </span>
              <span className="meta-sep" aria-hidden="true">
                ·
              </span>
              <span className="meta-mono">{probe.hex}</span>
            </>
          ) : (
            <span className="meta-hint">
              Piksel RGB değerini okumak için görsel üzerinde gezinin
            </span>
          )}
        </div>
      </div>
    </section>
  );
}
