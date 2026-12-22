import { Copy, Minus, Square, X } from 'lucide-react';

interface WindowControlsProps {
  maximized: boolean;
  onAction: (action: 'minimize' | 'maximize' | 'close') => void;
}

/** Windows'un başlık çubuğu yerine kullanılan küçült / büyüt / kapat düğmeleri. */
export function WindowControls({ maximized, onAction }: WindowControlsProps) {
  return (
    <div className="window-controls">
      <button
        type="button"
        className="window-btn"
        aria-label="Simge durumuna küçült"
        onClick={() => onAction('minimize')}
      >
        <Minus size={15} strokeWidth={1.6} aria-hidden="true" />
      </button>
      <button
        type="button"
        className="window-btn"
        aria-label={maximized ? 'Önceki boyut' : 'Büyüt'}
        onClick={() => onAction('maximize')}
      >
        {maximized ? (
          <Copy size={13} strokeWidth={1.6} className="icon-restore" aria-hidden="true" />
        ) : (
          <Square size={12} strokeWidth={1.8} aria-hidden="true" />
        )}
      </button>
      <button
        type="button"
        className="window-btn is-close"
        aria-label="Kapat"
        onClick={() => onAction('close')}
      >
        <X size={16} strokeWidth={1.6} aria-hidden="true" />
      </button>
    </div>
  );
}
