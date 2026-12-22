import { useId } from 'react';

interface ParamSliderProps {
  label: string;
  value: number;
  min: number;
  max: number;
  onChange: (value: number) => void;
}

/** Sürgü; değer kutuya yazılarak da girilebilir. */
export function ParamSlider({ label, value, min, max, onChange }: ParamSliderProps) {
  const id = useId();
  return (
    <div className="slider-field">
      <div className="slider-head">
        <label htmlFor={id}>{label}</label>
        <input
          key={value}
          type="number"
          className="slider-number"
          aria-label={`${label} (sayı)`}
          defaultValue={value}
          min={min}
          max={max}
          onBlur={(e) => {
            const v = Math.round(Number(e.target.value));
            if (e.target.value === '' || Number.isNaN(v)) e.target.value = String(value);
            else if (v !== value) onChange(Math.max(min, Math.min(max, v)));
          }}
          onKeyDown={(e) => {
            if (e.key === 'Enter') e.currentTarget.blur();
          }}
        />
      </div>
      <input
        id={id}
        type="range"
        min={min}
        max={max}
        value={value}
        style={{ '--fill': `${((value - min) / Math.max(1, max - min)) * 100}%` } as React.CSSProperties}
        onChange={(e) => onChange(Number(e.target.value))}
      />
    </div>
  );
}
