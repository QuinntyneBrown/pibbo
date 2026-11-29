// Home's lesson card in any progress state (issue #279): ?lesson=0 to ?lesson=5 games done.
// 0 says Start; 1 to 5 say Keep going. Every other state of Home is unchanged.
(function () {
  const done = new URLSearchParams(location.search).get('lesson');
  const card = document.querySelector('.lesson-card');
  if (!card || !/^[0-5]$/.test(done ?? '')) return;
  const n = Number(done);
  card.querySelectorAll('.dot').forEach((dot, i) => {
    dot.className = 'dot' + (i < n ? ' dot--done' : i === n ? ' dot--now' : '');
  });
  card.querySelector('.lesson-card__dots').setAttribute('aria-label', n + ' of 5 games done');
  const start = card.querySelector('.lesson-card__start');
  start.firstChild.textContent = n === 0 ? 'Start' : 'Keep going';
})();
