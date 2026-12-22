import { useEffect, useRef } from 'react';
import { FolderDown } from 'lucide-react';
import type { ResultInfo } from '../bridge/types';

interface ResultStripProps {
  results: ResultInfo[];
  selected: number;
  onSelect: (index: number) => void;
  onExportAll: () => void;
}

/** Bir ödev birden çok resim ürettiğinde hepsi burada küçük olarak sıralanır. */
export function ResultStrip({ results, selected, onSelect, onExportAll }: ResultStripProps) {
  const activeRef = useRef<HTMLButtonElement | null>(null);

  useEffect(() => {
    activeRef.current?.scrollIntoView({ block: 'nearest', inline: 'nearest' });
  }, [selected, results]);

  return (
    <div className="result-strip">
      <div
        className="result-strip-list"
        role="listbox"
        aria-label="Sonuç resimleri"
        onWheel={(e) => {
          if (!e.deltaX) e.currentTarget.scrollLeft += e.deltaY; // tekerlek şeridi yana kaydırır
        }}
      >
        {results.map((r, i) => (
          <button
            key={r.url}
            ref={i === selected ? activeRef : undefined}
            type="button"
            role="option"
            aria-selected={i === selected}
            className={`result-item${i === selected ? ' is-active' : ''}`}
            title={r.title}
            onClick={() => onSelect(i)}
            onKeyDown={(e) => {
              const step = e.key === 'ArrowRight' ? 1 : e.key === 'ArrowLeft' ? -1 : 0;
              const next = i + step;
              if (!step || next < 0 || next >= results.length) return;
              e.preventDefault();
              onSelect(next);
              const sibling = step > 0 ? e.currentTarget.nextSibling : e.currentTarget.previousSibling;
              (sibling as HTMLElement | null)?.focus();
            }}
          >
            <img src={`${r.url}?w=160`} alt="" className="result-thumb" loading="lazy" />
            <span className="result-title">{r.title}</span>
          </button>
        ))}
      </div>
      <button type="button" className="btn-secondary-inline" onClick={onExportAll}>
        <FolderDown size={14} aria-hidden="true" />
        <span>Tümünü Kaydet</span>
      </button>
    </div>
  );
}
