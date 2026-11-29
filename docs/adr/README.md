# Architecture decision records

| ADR | Title | Status |
|-----|-------|--------|
| [0001](0001-workspace-layout-and-library-boundaries.md) | Workspace layout and library boundaries | Accepted |
| [0002](0002-zoneless-signals-and-onpush.md) | Zoneless, signals and OnPush | Accepted |
| [0003](0003-self-hosted-fonts-and-assets.md) | Self-hosted fonts and assets, and the security headers | Accepted |
| [0004](0004-e2e-fixtures.md) | E2E fixtures: fixed clock, seeded random source, stand-in audio player, network guard | Accepted |
| [0005](0005-unit-tests-run-locally.md) | Unit tests run locally, not in CI | Accepted; open for the repository owner |
| [0006](0006-home-catalogue-and-activity-placeholders.md) | Home catalogue, placeholder activities and the tap rule | Accepted |
| [0007](0007-count-the-toys-round.md) | Count the toys: the round, retry, praise and the timer contract | Accepted |
| [0008](0008-sound-it-out-round-and-word-content.md) | Sound it out: the round, the word content and its build-time check | Accepted |
| [0009](0009-count-and-write-round.md) | Count and write: ten-frames, the digit pad and the round | Accepted; partly superseded by 0045 |
| [0010](0010-which-is-bigger-round.md) | Which is bigger: two cards, Check and the lined-up retry | Accepted |
| [0011](0011-rocket-countdown-round.md) | Rocket countdown: three choices, the track and the rocket | Accepted |
| [0012](0012-skip-count-round.md) | Skip-count: the number line, three choices and the step switch | Accepted |
| [0013](0013-add-together-round.md) | Add together: a star and a moon, turns ended by Done, and Check | Accepted; #1 and #2 superseded by 0042 |
| [0014](0014-counting-dance-round.md) | Counting dance: one recording a beat, pause, speed and a second screen on Home | Accepted |
| [0015](0015-letter-sounds-round.md) | Letter sounds: a pair match of letters and their sounds | Accepted |
| [0016](0016-ci-runs-one-critical-path-per-feature.md) | CI runs one critical acceptance path per feature | Accepted |
| [0017](0017-big-and-small-letters-round.md) | Big and small letters: a pair match of letter forms | Accepted |
| [0018](0018-spell-by-sound-round.md) | Spell by sound: boxes, a letter bank and Check | Accepted |
| [0019](0019-letter-groups-in-sound-it-out.md) | Letter groups in Sound it out: one tile, one recording | Accepted |
| [0020](0020-adjacent-consonants-in-sound-it-out.md) | Adjacent consonants in Sound it out: four tiles and the first two sounds | Accepted |
| [0021](0021-silent-e-in-sound-it-out.md) | Silent e in Sound it out: a quiet e the child adds and takes away | Accepted |
| [0022](0022-syllables-in-sound-it-out.md) | Longer words by syllable in Sound it out | Accepted |
| [0023](0023-words-and-pictures-round.md) | Words and pictures: a pair match of words and their pictures | Accepted |
| [0024](0024-spot-the-word-round.md) | Spot the word: every common word in a short story, and misses that come back | Accepted |
| [0025](0025-rhyme-time-round.md) | Rhyme time: choose every rhyme, then Check | Accepted |
| [0026](0026-guided-lesson-and-its-place-on-the-device.md) | Guided lesson: the path, and the one thing a lesson keeps on the device | Accepted |
| [0027](0027-check-game.md) | The check game: one question for each activity, and what the device keeps | Accepted; storage open for the repository owner |
| [0028](0028-practice-kept-on-the-device-and-a-grown-up-area.md) | Practice is kept on the device, and a grown-up has an area | Accepted |
| [0029](0029-grown-up-gate-and-area.md) | The grown-up gate and area: a corner padlock, three numbers in words, and Clear progress | Accepted |
| [0030](0030-performance-accessibility-and-privacy-checks.md) | Performance, accessibility and privacy: behaviour specs over every activity, and sweeps on request | Accepted |
| [0031](0031-explainer-films-from-the-running-app.md) | Explainer films: one a journey, pictured from the running app | Accepted |
| [0032](0032-offline-after-first-use.md) | Offline after first use: a small service worker of Pibbo's own, bounded to Pibbo's files | Accepted |
| [0033](0033-publish-to-azure-static-web-apps-from-main.md) | Every commit to main is published to Azure Static Web Apps | Accepted |
| [0034](0034-build-a-sentence-round.md) | Build a sentence: put the words on a strip, then Check | Accepted |
| [0035](0035-letter-sets-and-the-dress-up-box-theme.md) | Letter sets M N H R and E F Q T, and the Dress-up box theme | Accepted; amends 0017 and 0023 |
| [0036](0036-counting-dance-counts-to-20.md) | Counting dance counts 1 to 20, in rows of ten | Accepted; amends 0014 |
| [0037](0037-rocket-countdown-starts-from-3-and-stacks-below-768.md) | Rocket countdown starts from 3 to 20, and stacks below 768 px | Accepted; amends 0011 |
| [0038](0038-count-the-toys-scattered-spots-and-count-again.md) | Count the toys: scattered spots, and "count them again" starts the count afresh | Accepted; amends 0007 |
| [0039](0039-check-game-moves-on-after-a-wrong-answer.md) | The check game moves on after a wrong answer: "Good try! On to the next one." | Accepted; amends 0027 |
| [0040](0040-check-game-suggests-a-next-game.md) | The check game's results suggest a next game, and Try it opens it | Accepted; amends 0027 |
| [0041](0041-the-childs-name-optional-and-device-only.md) | A grown-up may set the child's name, kept on the device and never said | Accepted; supersedes the no-name parts of 0006, 0013 and 0028; amends 0029 |
| [0042](0042-add-together-both-players-add-at-once.md) | Add together: both players add at once, each with their own + and − | Accepted; supersedes 0013 #1 and #2 and the spoken turn in 0041 #3 |
| [0043](0043-stars-for-effort-kept-on-the-device.md) | Stars come back, for effort only, kept on the device and never taken away | Accepted; supersedes 0026 #2; amends 0027 #1 and 0028 #1 |
| [0044](0044-home-lesson-card-subject-tabs-and-headings.md) | Home leads with the lesson card, and pages its games by heading | Accepted; supersedes the Lesson picture of 0026 and More of 0014; amends 0041 and 0043 |
| [0045](0045-count-and-write-number-track-and-write-pad.md) | Count and write to 20: the number track and a forgiving write pad | Accepted; supersedes 0009 #1, #5, #6; amends 0009 |
| [0046](0046-brand-sheet-behind-the-gate.md) | The brand sheet is a grown-up screen behind the gate, with its tagline edited in place | Accepted; amends 0029 and 0041 #1 |
