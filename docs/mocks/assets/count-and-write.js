// Count and write to 20 (issue #280, ADR 0045): count along the track, then write on the pad.
// The mock plays its authored cells and pad; the app's rules live in @pibbo/domain.
(function () {
  const go = (state) => { location.href = state + '.html' + location.search; };
  const prompt = document.getElementById('prompt');
  const track = document.querySelector('.track');
  const cells = track ? Array.from(track.querySelectorAll('.track__cell')) : [];
  const target = 14;

  // Counting: only the ringed next number takes a touch; it fills and rings the one after.
  if (track && !track.classList.contains('track--small')) {
    track.addEventListener('click', (event) => {
      const cell = event.target.closest('.track__cell--next');
      if (!cell) return;
      const n = Number(cell.textContent);
      cell.className = 'track__cell track__cell--done';
      cell.disabled = true;
      cell.setAttribute('aria-label', n + ', counted');
      if (n + 1 === target) { go('default'); return; }
      const next = cells[n];
      next.className = 'track__cell track__cell--next press';
      next.disabled = false;
      next.setAttribute('aria-label', (n + 1) + ', tap to count');
      prompt.textContent = 'Count along! Tap ' + (n + 1) + '.';
    });
  }

  // Writing: one finger at a time draws a stroke; Clear and Check come with the first one.
  const pad = document.querySelector('.write-pad:not(.write-pad--idle):not([aria-disabled])');
  if (pad) {
    const surface = pad.querySelector('.write-pad__surface');
    const clear = pad.querySelector('.write-pad__clear');
    const check = document.querySelector('.answer-bar button');
    const goal = cells[target - 1];
    let active = null;
    let points = [];
    let ink = null;
    const at = (event) => {
      const box = surface.getBoundingClientRect();
      return [((event.clientX - box.left) / box.width) * 200, ((event.clientY - box.top) / box.height) * 120];
    };
    const written = (has) => {
      clear.disabled = !has;
      if (check) check.disabled = !has;
      if (goal) { goal.textContent = has ? String(target) : '?'; goal.classList.toggle('track__cell--written', has); }
    };
    surface.addEventListener('pointerdown', (event) => {
      if (active !== null || event.width > 120 || event.height > 120) return;
      active = event.pointerId;
      surface.setPointerCapture(event.pointerId);
      points = [at(event)];
      ink = document.createElementNS('http://www.w3.org/2000/svg', 'path');
      ink.setAttribute('class', 'write-pad__ink');
      surface.append(ink);
      ink.setAttribute('d', 'M' + points[0].join(' ') + ' l0 0');
    });
    surface.addEventListener('pointermove', (event) => {
      if (event.pointerId !== active) return;
      points.push(at(event));
      ink.setAttribute('d', 'M' + points.map((p) => p.map((v) => v.toFixed(1)).join(' ')).join(' L'));
    });
    const end = (event) => {
      if (event.pointerId !== active) return;
      active = null;
      written(true);
    };
    surface.addEventListener('pointerup', end);
    surface.addEventListener('pointercancel', end);
    clear.addEventListener('click', () => {
      surface.querySelectorAll('.write-pad__ink').forEach((path) => path.remove());
      written(false);
    });
    pad.querySelector('.write-pad__keys').addEventListener('click', () => go('keys'));
    if (check) check.addEventListener('click', () => go('correct'));
  }

  // The tap-only fallback: keys write digits into two boxes; the pencil goes back to the pad.
  const keys = document.querySelector('.digit-pad');
  if (keys && !keys.querySelector('.digit-pad__key--lit')) {
    const slots = Array.from(keys.querySelectorAll('.digit-pad__slot'));
    const clear = keys.querySelector('.digit-pad__clear');
    const check = document.querySelector('.answer-bar button');
    const digits = [];
    const show = () => {
      slots.forEach((slot, i) => {
        slot.textContent = digits[i] ?? '';
        slot.classList.toggle('digit-pad__slot--filled', digits[i] !== undefined);
      });
      clear.disabled = digits.length === 0;
      check.disabled = digits.length === 0;
      if (cells[target - 1]) cells[target - 1].textContent = digits.length ? String(target) : '?';
    };
    keys.querySelectorAll('.digit-pad__key').forEach((key) => key.addEventListener('click', () => {
      if (digits.length < 2) digits.push(Number(key.textContent));
      show();
    }));
    clear.addEventListener('click', () => { digits.length = 0; show(); });
    keys.querySelector('.digit-pad__write').addEventListener('click', () => go('default'));
    check.addEventListener('click', () => go(digits.join('') === String(target) ? 'correct' : 'hint'));
  }
})();
