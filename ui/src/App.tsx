import { useCallback, useEffect, useMemo, useRef, useState } from 'react';
import { AppWindow, Download, FolderOpen, Moon, RotateCcw, Sun } from 'lucide-react';
import { initHeroCanvas } from './webgl/heroCanvas';
import type { HistogramData } from './histogram';
import type {
  AssignmentInfo,
  Catalog,
  RunResult,
  RunSpec,
  SourceInfo,
  WindowState,
} from './bridge/types';
import { isWebView2Host, postToHost, subscribeHost } from './bridge/webview2Bridge';
import { HistogramChart } from './components/HistogramChart';
import { ComparisonViewport, type ViewMode } from './components/ComparisonViewport';
import { ResultStrip } from './components/ResultStrip';
import { ParamSlider } from './components/ParamSlider';
import { WindowControls } from './components/WindowControls';

type Theme = 'light' | 'dark';

const SAMPLES = [
  { id: 'default', name: 'Daireler' },
  { id: 'arch', name: 'Mimari' },
  { id: 'leaf', name: 'Botanik' },
  { id: 'gears', name: 'Dişliler' },
];

const THEME_KEY = 'optik_studyo_theme';
const RUN_DELAY_MS = 180;

/** Listelerde ilk resim çoğunlukla girişin kendisidir; ilk gerçek sonuçla başlanır. */
function firstResultIndex(result: RunResult): number {
  return result.results.length > 1 && /^Orijinal/i.test(result.results[0].title) ? 1 : 0;
}

export default function App() {
  const [theme, setTheme] = useState<Theme>(() =>
    window.localStorage.getItem(THEME_KEY) === 'dark' ? 'dark' : 'light'
  );
  const [windowState, setWindowState] = useState<WindowState>({ maximized: true, active: true });

  const [catalog, setCatalog] = useState<Catalog | null>(null);
  const [week, setWeek] = useState(1);
  const [source, setSource] = useState<SourceInfo | null>(null);
  const [spec, setSpec] = useState<RunSpec>({ assignmentId: null, values: [] });
  const [result, setResult] = useState<RunResult | null>(null);
  const [selected, setSelected] = useState(0);
  const [busy, setBusy] = useState(false);
  const [histogram, setHistogram] = useState<HistogramData | null>(null);

  const [viewMode, setViewMode] = useState<ViewMode>('compare');
  const [splitPct, setSplitPct] = useState(50);
  const [splitAnimate, setSplitAnimate] = useState(false);
  const [zoom, setZoom] = useState(100);

  const [toast, setToast] = useState<string | null>(null);

  const bgCanvasRef = useRef<HTMLCanvasElement | null>(null);
  const toastTimer = useRef(0);
  const requestId = useRef(0);
  const shownKey = useRef<string | null>('');
  const runKey = useRef<string | null>(null);

  const showToast = useCallback((message: string) => {
    setToast(message);
    window.clearTimeout(toastTimer.current);
    toastTimer.current = window.setTimeout(() => setToast(null), 3200);
  }, []);

  useEffect(() => {
    document.documentElement.setAttribute('data-theme', theme);
    window.localStorage.setItem(THEME_KEY, theme);
    postToHost('THEME', { theme }); // C# tarafındaki araç pencereleri de aynı temayı kullanır
  }, [theme]);

  useEffect(() => initHeroCanvas(bgCanvasRef.current), []);

  // ---------------------------------------------------------------- C#'tan gelen mesajlar
  useEffect(() => {
    const unsubscribe = subscribeHost((type, payload) => {
      switch (type) {
        case 'WINDOW_STATE':
          setWindowState(payload as WindowState);
          break;
        case 'CATALOG':
          setCatalog(payload as Catalog);
          break;
        case 'IMAGE_FROM_CSHARP':
          setSource(payload as SourceInfo);
          break;
        case 'PIPELINE_RESULT': {
          const next = payload as RunResult;
          if (next.requestId !== requestId.current) return; // daha yeni bir istek yolda
          setBusy(false);
          if (!next.ok) {
            showToast(`Hata: ${next.error}`);
            return;
          }
          // Aynı ödevde sürgü oynatılınca bakılan resim değişmesin
          const sameRun = shownKey.current === runKey.current;
          shownKey.current = runKey.current;
          setResult(next);
          setSelected((prev) =>
            sameRun && prev < next.results.length ? prev : firstResultIndex(next)
          );
          break;
        }
        case 'EXPORT_DONE':
          showToast((payload as { message: string }).message);
          break;
        case 'HOST_ERROR':
          setBusy(false);
          showToast(`Hata: ${(payload as { message: string }).message}`);
          break;
      }
    });
    postToHost('UI_READY', {});
    return unsubscribe;
  }, [showToast]);

  const assignments = useMemo(
    () => new Map(catalog?.weeks.flatMap((w) => w.assignments).map((a) => [a.id, a]) ?? []),
    [catalog]
  );
  const active: AssignmentInfo | null =
    (spec.assignmentId && assignments.get(spec.assignmentId)) || null;

  // Açık resim, ödev veya parametre değişince C# tarafında yeniden çalıştır
  useEffect(() => {
    if (!source) return;
    const timer = window.setTimeout(() => {
      runKey.current = spec.assignmentId;
      requestId.current += 1;
      setBusy(true);
      postToHost('APPLY_PIPELINE', { requestId: requestId.current, ...spec });
    }, RUN_DELAY_MS);
    return () => window.clearTimeout(timer);
  }, [source, spec]);

  // ---------------------------------------------------------------- Kullanıcı işlemleri
  const selectAssignment = (a: AssignmentInfo) => {
    if (a.id === spec.assignmentId) return;
    setSpec({ assignmentId: a.id, values: [] });
  };

  const openTool = (a: AssignmentInfo) => {
    postToHost('OPEN_TOOL', { ...spec, assignmentId: a.id });
    showToast(`${a.name} penceresi açılıyor.`);
  };

  const parameters =
    result && result.assignmentId === spec.assignmentId ? result.parameters : [];

  const setParameter = (index: number, value: number) =>
    setSpec((prev) => ({
      ...prev,
      values: parameters.map((p, i) => (i === index ? value : (prev.values[i] ?? p.value))),
    }));

  const openFile = () => postToHost('OPEN_NATIVE_FILE', {});

  const dropFile = (file: File) => {
    const reader = new FileReader();
    reader.onload = () => postToHost('DROP_FILE', { fileName: file.name, dataUrl: reader.result });
    reader.onerror = () => showToast('Dosya okunamadı.');
    reader.readAsDataURL(file);
  };

  if (!isWebView2Host()) {
    return (
      <div className="host-missing">
        <h1 className="subview-title">Optik Stüdyo</h1>
        <p>
          Bu arayüz tek başına çalışmaz. Görüntü işleme C# tarafında yapıldığı için
          GoruntuIsleme.exe ile açın.
        </p>
      </div>
    );
  }

  const shown = result?.results[selected] ?? null;
  const activeWeek = active?.id.split('-')[0];
  const parametersChanged = parameters.some((p) => p.value !== p.defaultValue);

  return (
    <div className="app-shell">
      <canvas ref={bgCanvasRef} className="backdrop-gl-canvas" aria-hidden="true" />

      <header className={`studio-header${windowState.active ? '' : ' is-inactive'}`}>
        <div className="brand-lockup">
          <svg
            className="brand-mark"
            width="22"
            height="22"
            viewBox="0 0 24 24"
            fill="none"
            aria-hidden="true"
          >
            <rect x="2.5" y="2.5" width="19" height="19" rx="4.5" stroke="currentColor" strokeWidth="1.9" />
            <circle cx="12" cy="12" r="4.5" stroke="currentColor" strokeWidth="1.9" />
            <line x1="12" y1="2.5" x2="12" y2="7.5" stroke="currentColor" strokeWidth="1.6" />
          </svg>
          <span className="brand-wordmark">Optik Stüdyo</span>
        </div>

        <div className="header-context">
          {active ? (
            <>
              <span className="header-context-week">Hafta {activeWeek}</span>
              <span className="header-context-name">{active.name}</span>
            </>
          ) : (
            <span className="header-context-week">Görüntü İşleme Ödevleri</span>
          )}
        </div>

        <div className="top-action-zone">
          <button
            type="button"
            className="btn-primary-header"
            disabled={!shown}
            onClick={() => postToHost('EXPORT_IMAGE', { index: selected })}
          >
            <Download size={15} aria-hidden="true" />
            <span>Dışa Aktar</span>
          </button>
          <WindowControls
            maximized={windowState.maximized}
            onAction={(action) => postToHost('WINDOW', { action })}
          />
        </div>
      </header>

      <main className="studio-main">
        <div className="workbench-layout">
          {/* SOL: kaynak görseller ve haftaların ödevleri */}
          <aside className="sidebar-left" aria-label="Kaynak görseller ve ödevler">
            <div className="sidebar-section">
              <div className="sidebar-section-head">
                <h2 className="sidebar-heading">Kaynak Görseller</h2>
                <button type="button" className="text-action-btn" onClick={openFile}>
                  <FolderOpen size={13} aria-hidden="true" />
                  <span>Yükle</span>
                </button>
              </div>
              <div className="sample-strip">
                {SAMPLES.map((s) => (
                  <button
                    key={s.id}
                    type="button"
                    className={`sample-item${source?.sampleId === s.id ? ' is-active' : ''}`}
                    title={s.name}
                    onClick={() => postToHost('SAMPLE_SELECTED', { sampleId: s.id, name: s.name })}
                  >
                    {s.id === 'default' ? (
                      <span className="sample-thumb sample-thumb-circles" aria-hidden="true" />
                    ) : (
                      <img src={`/samples/${s.id}.jpg`} alt="" className="sample-thumb" />
                    )}
                    <span className="sample-item-name">{s.name}</span>
                  </button>
                ))}
              </div>
            </div>

            <div className="sidebar-section sidebar-section-grow">
              <div className="sidebar-section-head">
                <h2 className="sidebar-heading">Hafta {week} Ödevleri</h2>
                <span className="meta-mono">
                  {catalog?.weeks[week - 1]?.assignments.length ?? ''}
                </span>
              </div>

              <div className="category-tabs" role="tablist" aria-label="Haftalar">
                {catalog?.weeks.map((w) => (
                  <button
                    key={w.number}
                    type="button"
                    role="tab"
                    aria-selected={week === w.number}
                    aria-label={w.title}
                    className={`cat-tab${week === w.number ? ' is-active' : ''}`}
                    onClick={() => setWeek(w.number)}
                  >
                    {w.number}
                  </button>
                ))}
              </div>

              <div className="algo-list" role="listbox" aria-label={`Hafta ${week} ödevleri`}>
                {catalog?.weeks[week - 1]?.assignments.map((a) => {
                  const isActive = a.id === spec.assignmentId;
                  return (
                    <button
                      key={a.id}
                      type="button"
                      role="option"
                      aria-selected={isActive}
                      className={`algo-item${isActive ? ' is-active' : ''}`}
                      onClick={() => selectAssignment(a)}
                      onDoubleClick={a.interactive ? () => openTool(a) : undefined}
                    >
                      <span className="algo-item-name">{a.name}</span>
                      {a.interactive && (
                        <AppWindow
                          size={13}
                          className="algo-item-icon"
                          aria-label="Kendi penceresinde açılır"
                        />
                      )}
                    </button>
                  );
                })}
              </div>
            </div>

            <div className="sidebar-footer-bar">
              <button
                type="button"
                className="theme-switch-btn"
                onClick={() => setTheme(theme === 'light' ? 'dark' : 'light')}
              >
                {theme === 'light' ? (
                  <Moon size={15} aria-hidden="true" />
                ) : (
                  <Sun size={15} aria-hidden="true" />
                )}
                <span>{theme === 'light' ? 'Koyu Tema' : 'Açık Tema'}</span>
              </button>
            </div>
          </aside>

          {/* ORTA: karşılaştırma sahnesi */}
          <ComparisonViewport
            originalUrl={result?.originalUrl ?? null}
            processedUrl={shown?.url ?? null}
            onHistogram={setHistogram}
            canCompare={result?.usesInput ?? true}
            viewMode={viewMode}
            onChangeViewMode={setViewMode}
            splitPct={splitPct}
            onChangeSplitPct={(pct, animate) => {
              setSplitAnimate(animate);
              setSplitPct(pct);
            }}
            splitAnimate={splitAnimate}
            zoom={zoom}
            onChangeZoom={setZoom}
            imageName={result?.usesInput === false ? 'Hazır örnek' : (source?.fileName ?? '')}
            algorithmName={shown?.title ?? ''}
            durationMs={result?.elapsedMs ?? 0}
            isLoading={busy}
            onDropFile={dropFile}
            onTriggerFilePicker={openFile}
            onExportPng={() => postToHost('EXPORT_IMAGE', { index: selected })}
          >
            {active?.interactive && (
              <div className="tool-bar">
                <span>Bu ödev fare veya kamera ile çalışır, kendi penceresinde açılır.</span>
                <button
                  type="button"
                  className="btn-primary-inline"
                  onClick={() => openTool(active)}
                >
                  <AppWindow size={15} aria-hidden="true" />
                  <span>Aracı Aç</span>
                </button>
              </div>
            )}
            {result && result.results.length > 1 && (
              <ResultStrip
                results={result.results}
                selected={selected}
                onSelect={setSelected}
                onExportAll={() => postToHost('EXPORT_ALL', {})}
              />
            )}
          </ComparisonViewport>

          {/* SAĞ: ödev bilgisi, parametreler, histogram */}
          <aside className="sidebar-right" aria-label="Parametreler ve histogram">
            <div className="sidebar-section">
              <h2 className="sidebar-heading">
                {active ? `Aktif Ödev · Hafta ${activeWeek}` : 'Aktif Ödev'}
              </h2>
              <div className="active-algo-summary">
                <div className="active-algo-title">{active?.name ?? 'Henüz ödev seçilmedi'}</div>
                <p className="active-algo-desc">
                  {active?.description ??
                    'Soldan bir hafta ve ödev seçin. Ödev açık resme hemen uygulanır.'}
                </p>
              </div>
            </div>

            {parameters.length > 0 && (
              <div className="sidebar-section">
                <div className="sidebar-section-head">
                  <h2 className="sidebar-heading">Ödev Parametreleri</h2>
                  <button
                    type="button"
                    className="text-action-btn"
                    disabled={!parametersChanged}
                    onClick={() => setSpec((prev) => ({ ...prev, values: [] }))}
                  >
                    <RotateCcw size={13} aria-hidden="true" />
                    <span>Sıfırla</span>
                  </button>
                </div>
                <div className="controls-stack">
                  {parameters.map((p, i) => (
                    <ParamSlider
                      key={p.label}
                      label={p.label}
                      value={Math.min(p.max, spec.values[i] ?? p.value)}
                      min={p.min}
                      max={p.max}
                      onChange={(v) => setParameter(i, v)}
                    />
                  ))}
                </div>
              </div>
            )}

            <div className="sidebar-section">
              <div className="sidebar-section-head">
                <h2 className="sidebar-heading">Canlı Histogram</h2>
                <span className="meta-mono">256 değer</span>
              </div>
              <HistogramChart histogram={histogram} theme={theme} />
            </div>
          </aside>
        </div>
      </main>

      {toast && (
        <div className="studio-toast" role="status" aria-live="polite">
          {toast}
        </div>
      )}
    </div>
  );
}
