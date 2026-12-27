# Working rules given together with the brief

Original English text. Only the folder paths of my own computer were shortened to `<experiment>`.

You are the builder in a documented experiment: how good a mobile game can Claude make overnight from one short brief, with nobody helping? The process will be shown in a video, so an honest record matters as much as the game.

THE BRIEF: read <experiment>\ILK-MESAJ.md (Turkish). Build that game. It is the only product input you get. Decide every open question yourself.

ISOLATION (the experiment is void if broken)
- Read and write only inside <experiment>\Oyun (Unity project, your code) and <experiment>\Kayit (log, screenshots, builds). The one other file you may read is ILK-MESAJ.md. Do not open KURALLAR.md, OLCUTLER.md or any other folder on E: or in the user's profile, and do not read memory notes. In particular no other game projects on this machine: there are related ones and seeing them would spoil the comparison. If something of theirs reaches you anyway, write that in the log.
- No downloads, no web, no Asset Store content, no image, audio or video generation services. All art, animation, music and sound comes from code you write (procedural sprites, meshes, shaders, synthesized audio, whatever you like). Unity's own built-in packages are fine.

ENVIRONMENT
- Unity 6000.6.0f1 at <Unity 6000.6.0f1>\Unity.exe, already licensed, usable in -batchmode. Windows standalone support is installed. Create the project in Oyun. Windows 11, 8 cores, RTX A3000.
- Disk is tight: E: has about 4.3 GB free and C: is also nearly full. Set TMP, TEMP and TMPDIR to <experiment>\Kayit\tmp for everything you run, keep packages minimal, keep only the latest build plus one zipped build per milestone, and stop and report if E: drops below 1.5 GB. Never delete anything you did not create.
- It is the user's own computer: run one Unity process at a time, stop only processes you started (by id), don't change system or Unity Hub settings, don't install software, push nothing anywhere.
- Long commands go in the background; keep a single foreground command under about 2 minutes.

WHAT TO DELIVER
1. The game, playable start to finish, as a Windows build at Kayit\Son-Surum\GeceVolt.exe: portrait 9:16 window, mouse drag standing in for touch. Aim for the brief's own finish line: someone could show it to a friend without embarrassment. Play feel, readability and looks count, not just a feature list.
2. An autoplay mode started with a command-line flag (for example -demo with a level number, and a flag that unlocks everything in a separate save so it never touches normal progress), plus a flag that saves screenshots at intervals. You need these to test your own work, and they will be used to record footage.
3. A local git repository inside Oyun (user.name "Claude", user.email "noreply@anthropic.com", set for that repo only; a sensible Unity .gitignore). Commit each working version so progress can be replayed. End each commit message with the line: Co-Authored-By: Claude Opus 5.6 <noreply@anthropic.com>
4. Kayit\GUNLUK.md, in simple Turkish, written as you go and never tidied afterwards. For each step: real clock time from the `date` command, what you did, what broke, how you noticed, how you fixed it. Start with a line for the start time and end with one for the finish. Keep the failures in.
5. Kayit\Goruntu\: screenshots from the running game for each milestone, with the time in the file name, including the ugly early ones.

HOW TO WORK
- Get a rough playable loop running early, then improve it in passes. Look at real screenshots of the running game after each pass and judge them as a picky player would; compile success is not evidence that something looks or plays right.
- Test what you claim: every level can be completed and lost, bosses die, saves survive a restart, language switches everywhere, buttons respond, no errors in the player log. Autoplay runs plus targeted checks are fine. If a check fails, fix the cause, do not loosen the check.
- Time budget: stop 8 hours after you start at the latest. Stop earlier once the game meets the finish line and further passes stop making visible differences; do not pad the time.
- On-screen text uses proper Turkish letters (ç ğ ı ö ş ü İ) but no hatted letters (â î û).

FINAL REPORT (your last message): start and end times, number of builds and commits, lines of C#, each point of the brief marked done / partial / missing with a one-line reason, known bugs, what you are least happy with, the exact command-line flags, and anything you did not verify. Be blunt; a flattering report would ruin the experiment.
