export interface HistogramData {
  r: Uint32Array;
  g: Uint32Array;
  b: Uint32Array;
  luma: Uint32Array;
  maxCount: number;
  meanLuma: number;
  stdDevLuma: number;
}

/** C#'tan gelen sonuç resminin histogramı. Gri değer C# tarafındaki formülle aynıdır. */
export function computeHistogram(rgba: Uint8ClampedArray): HistogramData {
  const r = new Uint32Array(256);
  const g = new Uint32Array(256);
  const b = new Uint32Array(256);
  const luma = new Uint32Array(256);
  const total = rgba.length / 4;
  let sum = 0;
  let sum2 = 0;
  for (let i = 0; i < rgba.length; i += 4) {
    const l = Math.round(0.299 * rgba[i] + 0.587 * rgba[i + 1] + 0.114 * rgba[i + 2]);
    r[rgba[i]]++;
    g[rgba[i + 1]]++;
    b[rgba[i + 2]]++;
    luma[l]++;
    sum += l;
    sum2 += l * l;
  }

  // Uçlardaki (0, 255) yığılma grafiği ezmesin; resim neredeyse iki renkliyse onlar da sayılır
  let maxCount = 1;
  for (let v = 2; v < 254; v++) maxCount = Math.max(maxCount, r[v], g[v], b[v], luma[v]);
  if (maxCount < total * 0.002) {
    for (let v = 0; v < 256; v++) maxCount = Math.max(maxCount, luma[v]);
  }

  const mean = total > 0 ? sum / total : 0;
  return {
    r,
    g,
    b,
    luma,
    maxCount,
    meanLuma: mean,
    stdDevLuma: total > 0 ? Math.sqrt(Math.max(0, sum2 / total - mean * mean)) : 0,
  };
}
