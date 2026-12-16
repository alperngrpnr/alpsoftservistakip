import { Dimensions, PixelRatio, useWindowDimensions } from 'react-native';

const BASE_WIDTH = 390;
const BASE_HEIGHT = 844;

const { width: INIT_W, height: INIT_H } = Dimensions.get('window');

function clamp(val: number, min: number, max: number): number {
  return Math.min(max, Math.max(min, val));
}

export function scale(size: number, width = INIT_W): number {
  const ratio = clamp(width / BASE_WIDTH, 0.88, 1.12);
  return PixelRatio.roundToNearestPixel(size * ratio);
}

export function verticalScale(size: number, height = INIT_H): number {
  const ratio = clamp(height / BASE_HEIGHT, 0.88, 1.12);
  return PixelRatio.roundToNearestPixel(size * ratio);
}

export function ms(size: number, factor = 0.45, width = INIT_W): number {
  const scaled = scale(size, width);
  return PixelRatio.roundToNearestPixel(size + (scaled - size) * factor);
}

export function useLayoutMetrics() {
  const { width, height } = useWindowDimensions();
  const contentPad = ms(16, 0.4, width);
  const gap = ms(10, 0.4, width);
  const innerWidth = Math.max(280, width - contentPad * 2);
  const col2Width = Math.floor((innerWidth - gap) / 2);
  const col3Width = Math.floor((innerWidth - gap * 2) / 3);

  return {
    width,
    height,
    contentPad,
    gap,
    innerWidth,
    col2Width,
    col3Width,
    s: (v: number) => scale(v, width),
    ms: (v: number, f = 0.45) => ms(v, f, width),
  };
}
