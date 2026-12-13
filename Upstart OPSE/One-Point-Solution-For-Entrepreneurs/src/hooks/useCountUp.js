import { useEffect, useState } from "react";

export function useCountUp(end, duration = 1200, startWhen = true) {
  const [value, setValue] = useState(0);

  useEffect(() => {
    if (!startWhen)
    {
      return;
    }

    const target = Number(end) || 0;
    if (target === 0) {
      setValue(0);
      return;
    }

    let frame;
    const start = performance.now();

    const tick = (now) => {
      const progress = Math.min((now - start) / duration, 1);
      const eased = 1 - Math.pow(1 - progress, 3);
      setValue(Math.round(eased * target));
      if (progress < 1)
      {
        frame = requestAnimationFrame(tick);
      }
    };

    frame = requestAnimationFrame(tick);
    return () => cancelAnimationFrame(frame);
  }, [end, duration, startWhen]);

  return value;
}
