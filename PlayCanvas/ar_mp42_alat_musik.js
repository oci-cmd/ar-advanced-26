// Assets/scripts/ar_mp42_alat_musik.js
// CONTOH PROJEK NO. 42 — AR ALAT MUSIK TRADISIONAL (GAMELAN SLENDRO & ANGKLUNG BAMBU)
// Jalur A: PlayCanvas.com WebAR + Web Audio API (Suara Nada Asli Tanpa File MP3 Eksternal!)
// Referensi Unity 3D: https://github.com/oci-cmd/ar-advanced-26/tree/mini-projek-42-alat-musik
//
// Cara Pasang Singkat:
// 1. Buat Blank Project di playcanvas.com -> Settings -> Rendering -> CENTANG "Transparent Canvas".
// 2. Buat script ar_mp42_alat_musik.js -> tempel kode -> Ctrl+S.
// 3. Pasang pada Entity "Camera" -> klik Parse -> isi Nama/NIM -> Launch!

var ArMp42AlatMusik = pc.createScript('arMp42AlatMusik');

ArMp42AlatMusik.attributes.add('namaMahasiswa', { type: 'string', default: 'ISI NAMA ANDA', title: 'Nama Mahasiswa' });
ArMp42AlatMusik.attributes.add('nimMahasiswa', { type: 'string', default: 'ISI NIM ANDA', title: 'NIM Mahasiswa' });

ArMp42AlatMusik.prototype.initialize = function () {
    this._mode = 'READY';       // READY | CAMERA_FALLBACK | ORBIT_3D
    this._instrument = 'GAMELAN'; // GAMELAN | ANGKLUNG
    this._audioCtx = null;
    this._stream = null;
    this._videoEl = null;
    this._bars = [];
    this._lastNoteText = 'Ketuk bilah/tabung untuk memainkan nada';
    this._melodyTimer = null;
    this._yawDeg = 0;

    // Tangga nada Gamelan Saron Slendro (1-2-3-5-6) & Angklung Diatonis (Do-Re-Mi-Sol-La-Do)
    this._notesGamelan = [
        { label: '1 (Ji)', freq: 261.63, color: [0.85, 0.65, 0.18] },
        { label: '2 (Ro)', freq: 300.00, color: [0.88, 0.68, 0.20] },
        { label: '3 (Lu)', freq: 344.00, color: [0.90, 0.72, 0.22] },
        { label: '5 (Ma)', freq: 396.00, color: [0.92, 0.75, 0.24] },
        { label: '6 (Nem)', freq: 454.00, color: [0.95, 0.78, 0.26] }
    ];
    this._notesAngklung = [
        { label: 'Do (C4)', freq: 261.63, color: [0.76, 0.58, 0.34] },
        { label: 'Re (D4)', freq: 293.66, color: [0.79, 0.61, 0.36] },
        { label: 'Mi (E4)', freq: 329.63, color: [0.82, 0.64, 0.38] },
        { label: 'Sol (G4)', freq: 392.00, color: [0.85, 0.67, 0.40] },
        { label: 'La (A4)', freq: 440.00, color: [0.88, 0.70, 0.42] },
        { label: 'Do (C5)', freq: 523.25, color: [0.91, 0.73, 0.45] }
    ];

    this._setupSceneAndLight();
    this._buildInstrument3D();
    this._buildUi();
    this._bindTouch();
};

ArMp42AlatMusik.prototype._ensureAudio = function () {
    if (!this._audioCtx) {
        var AC = window.AudioContext || window.webkitAudioContext;
        if (AC) this._audioCtx = new AC();
    }
    if (this._audioCtx && this._audioCtx.state === 'suspended') {
        this._audioCtx.resume();
    }
};

ArMp42AlatMusik.prototype._playNote = function (idx) {
    this._ensureAudio();
    var list = this._instrument === 'GAMELAN' ? this._notesGamelan : this._notesAngklung;
    if (idx < 0 || idx >= list.length) return;
    var n = list[idx];
    this._lastNoteText = this._instrument + ' — Nada ' + n.label + ' (' + n.freq.toFixed(1) + ' Hz)';
    this._refreshHud();

    // Animasi getar visual pada bilah/tabung
    if (this._bars[idx]) {
        this._bars[idx].shake = 1.0;
    }

    if (!this._audioCtx) return;
    var now = this._audioCtx.currentTime;

    if (this._instrument === 'GAMELAN') {
        // Sintesis perunggu metalik gamelan (fundamental + overtone inharmonik ringan)
        var freqs = [n.freq, n.freq * 2.02, n.freq * 2.76];
        var gains = [0.35, 0.14, 0.08];
        for (var i = 0; i < freqs.length; i++) {
            var osc = this._audioCtx.createOscillator();
            var gain = this._audioCtx.createGain();
            osc.type = i === 0 ? 'triangle' : 'sine';
            osc.frequency.setValueAtTime(freqs[i], now);
            gain.gain.setValueAtTime(0.001, now);
            gain.gain.exponentialRampToValueAtTime(gains[i], now + 0.015);
            gain.gain.exponentialRampToValueAtTime(0.0008, now + 1.45);
            osc.connect(gain);
            gain.connect(this._audioCtx.destination);
            osc.start(now);
            osc.stop(now + 1.5);
        }
    } else {
        // Sintesis bambu angklung (bergetar tremolo halus)
        var oscA = this._audioCtx.createOscillator();
        var oscB = this._audioCtx.createOscillator();
        var lfo = this._audioCtx.createOscillator();
        var lfoGain = this._audioCtx.createGain();
        var mainGain = this._audioCtx.createGain();

        oscA.type = 'sine';
        oscB.type = 'triangle';
        oscA.frequency.setValueAtTime(n.freq, now);
        oscB.frequency.setValueAtTime(n.freq * 2.0, now);

        lfo.frequency.setValueAtTime(14, now); // Efek getaran tangan angklung
        lfoGain.gain.setValueAtTime(0.14, now);

        mainGain.gain.setValueAtTime(0.24, now);
        mainGain.gain.exponentialRampToValueAtTime(0.001, now + 0.95);

        lfo.connect(lfoGain);
        lfoGain.connect(mainGain.gain);
        oscA.connect(mainGain);
        oscB.connect(mainGain);
        mainGain.connect(this._audioCtx.destination);

        oscA.start(now);
        oscB.start(now);
        lfo.start(now);
        oscA.stop(now + 1.0);
        oscB.stop(now + 1.0);
        lfo.stop(now + 1.0);
    }
};

ArMp42AlatMusik.prototype._setupSceneAndLight = function () {
    if (this.entity.camera) {
        this.entity.camera.clearColor = new pc.Color(0, 0, 0, 0);
        this.entity.camera.clearColorBuffer = true;
        this.entity.camera.layers = this.entity.camera.layers.filter(function (id) {
            return id !== pc.LAYERID_SKYBOX;
        });
    }
    this.entity.setPosition(0, 0.42, 0);
    this.entity.setEulerAngles(-16, 0, 0);

    var light = this.app.root.findByName('Light');
    if (!light) {
        light = new pc.Entity('Light');
        light.addComponent('light', { type: 'directional', intensity: 1.35, castShadows: true });
        light.setEulerAngles(48, 30, 0);
        this.app.root.addChild(light);
    }
    var plane = this.app.root.findByName('Plane');
    if (plane) plane.enabled = false;
    var box = this.app.root.findByName('Box');
    if (box) box.enabled = false;
};

ArMp42AlatMusik.prototype._makeMat = function (r, g, b, metal) {
    var m = new pc.StandardMaterial();
    m.diffuse = new pc.Color(r, g, b);
    m.metalness = metal ? 0.72 : 0.08;
    m.roughness = metal ? 0.30 : 0.65;
    m.useMetalness = true;
    m.update();
    return m;
};

ArMp42AlatMusik.prototype._buildInstrument3D = function () {
    if (this._rootInst) this._rootInst.destroy();
    this._bars = [];

    var root = new pc.Entity('InstrumentRoot');
    root.setPosition(0, 0.02, -1.2);
    root.setEulerAngles(0, this._yawDeg, 0);
    this.app.root.addChild(root);
    this._rootInst = root;

    // Rangka kayu dasar (rancak)
    var base = new pc.Entity('RancakKayu');
    base.addComponent('render', { type: 'box' });
    base.setPosition(0, 0.04, 0);
    base.setLocalScale(0.95, 0.08, 0.30);
    base.render.meshInstances[0].material = this._makeMat(0.32, 0.16, 0.07, false);
    root.addChild(base);

    var list = this._instrument === 'GAMELAN' ? this._notesGamelan : this._notesAngklung;
    var count = list.length;
    var spacing = 0.80 / Math.max(1, count - 1);

    for (var i = 0; i < count; i++) {
        var x = -0.40 + i * spacing;
        var item = new pc.Entity('Note_' + i);
        var mat = this._makeMat(list[i].color[0], list[i].color[1], list[i].color[2], this._instrument === 'GAMELAN');
        if (this._instrument === 'GAMELAN') {
            item.addComponent('render', { type: 'box' });
            var lenZ = 0.25 - i * 0.018;
            item.setPosition(x, 0.11, 0);
            item.setLocalScale(0.115, 0.03, lenZ);
        } else {
            item.addComponent('render', { type: 'cylinder' });
            var h = 0.38 - i * 0.035;
            item.setPosition(x, 0.08 + h * 0.5, 0);
            item.setLocalScale(0.068, h, 0.068);
        }
        item.render.meshInstances[0].material = mat;
        root.addChild(item);
        this._bars.push({ entity: item, basePos: item.getLocalPosition().clone(), mat: mat, baseCol: list[i].color, shake: 0 });
    }
    this._rebuildNoteButtons();
};

ArMp42AlatMusik.prototype._buildUi = function () {
    var old = document.getElementById('mp42-ui');
    if (old) old.remove();

    var ui = document.createElement('div');
    ui.id = 'mp42-ui';
    ui.style.cssText = 'position:fixed;inset:0;pointer-events:none;z-index:9999;font-family:system-ui,sans-serif;';

    var hud = document.createElement('div');
    hud.style.cssText =
        'position:fixed;top:10px;left:10px;right:10px;max-width:440px;pointer-events:auto;' +
        'background:rgba(15,23,42,0.88);color:#f8fafc;padding:10px 12px;border-radius:10px;' +
        'border:1px solid rgba(251,191,36,0.65);font-size:11.8px;line-height:1.45;';
    this._hudEl = hud;
    ui.appendChild(hud);

    var noteBar = document.createElement('div');
    noteBar.id = 'mp42-notes-bar';
    noteBar.style.cssText =
        'position:fixed;bottom:68px;left:8px;right:8px;display:flex;flex-wrap:wrap;gap:6px;justify-content:center;pointer-events:auto;';
    ui.appendChild(noteBar);
    this._noteBar = noteBar;

    var bar = document.createElement('div');
    bar.style.cssText =
        'position:fixed;bottom:14px;left:8px;right:8px;display:flex;flex-wrap:wrap;gap:7px;justify-content:center;pointer-events:auto;';
    var self = this;
    var mk = function (txt, bg, fn) {
        var b = document.createElement('button');
        b.textContent = txt;
        b.style.cssText = 'padding:8px 12px;border:0;border-radius:999px;color:#fff;font-weight:700;font-size:11.5px;background:' + bg + ';cursor:pointer;';
        b.addEventListener('click', function (e) { e.stopPropagation(); fn(); });
        return b;
    };

    this._btnCam = mk('Mulai Kamera AR', '#0284c7', function () { self.startCamera(); });
    this._btnInst = mk('Ubah: Angklung Bambu', '#b45309', function () { self.toggleInstrument(); });
    this._btnDemo = mk('Putar Demo Lagu', '#16a34a', function () { self.playDemoMelody(); });
    this._btnOrbit = mk('Mode 3D Orbit', '#4f46e5', function () { self.activateOrbit3d(); });

    bar.appendChild(this._btnCam);
    bar.appendChild(this._btnInst);
    bar.appendChild(this._btnDemo);
    bar.appendChild(this._btnOrbit);
    ui.appendChild(bar);
    document.body.appendChild(ui);
    this._uiRoot = ui;
    this._rebuildNoteButtons();
    this._refreshHud();
};

ArMp42AlatMusik.prototype._rebuildNoteButtons = function () {
    if (!this._noteBar) return;
    this._noteBar.innerHTML = '';
    var list = this._instrument === 'GAMELAN' ? this._notesGamelan : this._notesAngklung;
    var self = this;
    for (var i = 0; i < list.length; i++) {
        (function (idx, item) {
            var b = document.createElement('button');
            b.textContent = item.label;
            b.style.cssText = 'padding:8px 11px;border:1px solid #fbbf24;border-radius:8px;color:#fef3c7;font-weight:700;font-size:11.5px;background:rgba(120,53,15,0.92);cursor:pointer;';
            b.addEventListener('click', function (e) { e.stopPropagation(); self._playNote(idx); });
            self._noteBar.appendChild(b);
        })(i, list[i]);
    }
};

ArMp42AlatMusik.prototype.toggleInstrument = function () {
    this._instrument = this._instrument === 'GAMELAN' ? 'ANGKLUNG' : 'GAMELAN';
    this._btnInst.textContent = this._instrument === 'GAMELAN' ? 'Ubah: Angklung Bambu' : 'Ubah: Gamelan Saron';
    this._lastNoteText = 'Alat aktif: ' + this._instrument;
    this._buildInstrument3D();
    this._refreshHud();
};

ArMp42AlatMusik.prototype.playDemoMelody = function () {
    var self = this;
    var seq = this._instrument === 'GAMELAN' ? [0, 1, 2, 1, 0, 2, 3, 4, 3, 2, 0] : [0, 1, 2, 3, 4, 5, 4, 3, 2, 0];
    var step = 0;
    if (this._melodyTimer) clearInterval(this._melodyTimer);
    this._playNote(seq[step++]);
    this._melodyTimer = setInterval(function () {
        if (step >= seq.length) {
            clearInterval(self._melodyTimer);
            self._melodyTimer = null;
            return;
        }
        self._playNote(seq[step++]);
    }, 420);
};

ArMp42AlatMusik.prototype.startCamera = function () {
    var self = this;
    this._mode = 'CAMERA_FALLBACK';
    if (this.entity.camera) this.entity.camera.clearColor = new pc.Color(0, 0, 0, 0);
    if (!this._videoEl) {
        var v = document.createElement('video');
        v.setAttribute('autoplay', ''); v.setAttribute('playsinline', ''); v.muted = true;
        v.style.cssText = 'position:fixed;inset:0;width:100%;height:100%;object-fit:cover;z-index:0;';
        document.body.prepend(v);
        this._videoEl = v;
    }
    if (navigator.mediaDevices && navigator.mediaDevices.getUserMedia && !this._stream) {
        navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' }, audio: false })
            .then(function (s) { self._stream = s; self._videoEl.srcObject = s; self._videoEl.play(); })
            .catch(function () { self.activateOrbit3d(); });
    }
    this._refreshHud();
};

ArMp42AlatMusik.prototype.activateOrbit3d = function () {
    if (this._stream) {
        var t = this._stream.getTracks();
        for (var i = 0; i < t.length; i++) t[i].stop();
        this._stream = null;
    }
    if (this._videoEl) { this._videoEl.remove(); this._videoEl = null; }
    this._mode = 'ORBIT_3D';
    if (this.entity.camera) this.entity.camera.clearColor = new pc.Color(0.95, 0.94, 0.90, 1.0);
    this._refreshHud();
};

ArMp42AlatMusik.prototype._bindTouch = function () {
    var self = this, dragging = false, lx = 0;
    var down = function (e) { if (e.target.tagName !== 'BUTTON') { dragging = true; lx = e.clientX; } };
    var move = function (e) {
        if (!dragging || !self._rootInst) return;
        self._yawDeg += (e.clientX - lx) * 0.5;
        lx = e.clientX;
        self._rootInst.setEulerAngles(0, self._yawDeg, 0);
    };
    var up = function () { dragging = false; };
    window.addEventListener('pointerdown', down);
    window.addEventListener('pointermove', move);
    window.addEventListener('pointerup', up);
    this.on('destroy', function () {
        if (self._melodyTimer) clearInterval(self._melodyTimer);
        window.removeEventListener('pointerdown', down);
        window.removeEventListener('pointermove', move);
        window.removeEventListener('pointerup', up);
        if (self._uiRoot) self._uiRoot.remove();
        self.activateOrbit3d();
    });
};

ArMp42AlatMusik.prototype._refreshHud = function () {
    if (!this._hudEl) return;
    this._hudEl.innerHTML =
        '<b>NO.42 AR ALAT MUSIK TRADISIONAL | ' + this.namaMahasiswa + ' (' + this.nimMahasiswa + ')</b><br>' +
        'Mode: ' + this._mode + ' | Instrumen: <b>' + this._instrument + '</b><br>' +
        'Status: ' + this._lastNoteText;
};

ArMp42AlatMusik.prototype.update = function (dt) {
    for (var i = 0; i < this._bars.length; i++) {
        var b = this._bars[i];
        if (b.shake > 0.01) {
            b.shake = Math.max(0, b.shake - dt * 2.4);
            var off = Math.sin(b.shake * 35) * 0.012 * b.shake;
            b.entity.setLocalPosition(b.basePos.x + off, b.basePos.y, b.basePos.z);
            b.mat.emissive.set(0.75 * b.shake, 0.52 * b.shake, 0.05 * b.shake);
            b.mat.update();
        }
    }
};
