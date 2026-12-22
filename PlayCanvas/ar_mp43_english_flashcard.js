// Assets/scripts/ar_mp43_english_flashcard.js
// CONTOH PROJEK NO. 43 — AR FLASHCARD BAHASA INGGRIS 3D (AUDIO NATIVE EN-US / EN-GB!)
// Jalur A: PlayCanvas.com WebAR + Web Speech API (Pengucapan Inggris Akurat!)
// Referensi Unity 3D: https://github.com/oci-cmd/ar-advanced-26/tree/mini-projek-43-flashcard-en

var ArMp43EnglishFlashcard = pc.createScript('arMp43EnglishFlashcard');

ArMp43EnglishFlashcard.attributes.add('namaMahasiswa', { type: 'string', default: 'ISI NAMA ANDA', title: 'Nama Mahasiswa' });
ArMp43EnglishFlashcard.attributes.add('nimMahasiswa', { type: 'string', default: 'ISI NIM ANDA', title: 'NIM Mahasiswa' });

ArMp43EnglishFlashcard.prototype.initialize = function () {
    this._mode = 'READY';
    this._accent = 'en-US';
    this._idx = 0;
    this._quizMode = false;
    this._quizTarget = 0;
    this._score = 0;
    this._stream = null;
    this._videoEl = null;
    this._yawDeg = 20;

    this._cards = [
        { word: 'APPLE',  ipa: '/ˈæp.əl/',   id: 'Apel',   color: [0.88, 0.14, 0.18], type: 'apple'  },
        { word: 'CAR',    ipa: '/kɑːr/',     id: 'Mobil',  color: [0.12, 0.45, 0.90], type: 'car'    },
        { word: 'ROCKET', ipa: '/ˈrɒk.ɪt/',  id: 'Roket',  color: [0.92, 0.94, 0.97], type: 'rocket' },
        { word: 'HOUSE',  ipa: '/haʊs/',     id: 'Rumah',  color: [0.95, 0.85, 0.65], type: 'house'  },
        { word: 'ROBOT',  ipa: '/ˈroʊ.bɒt/', id: 'Robot',  color: [0.22, 0.68, 0.88], type: 'robot'  },
        { word: 'PLANET', ipa: '/ˈplæn.ɪt/', id: 'Planet', color: [0.18, 0.56, 0.92], type: 'planet' }
    ];

    this._setupScene();
    this._buildCardModel();
    this._buildUi();
    this._bindTouch();
};

ArMp43EnglishFlashcard.prototype._setupScene = function () {
    if (this.entity.camera) {
        this.entity.camera.clearColor = new pc.Color(0, 0, 0, 0);
        this.entity.camera.clearColorBuffer = true;
        this.entity.camera.layers = this.entity.camera.layers.filter(function (id) {
            return id !== pc.LAYERID_SKYBOX;
        });
    }
    this.entity.setPosition(0, 0.35, 0);
    this.entity.setEulerAngles(-12, 0, 0);

    var light = this.app.root.findByName('Light');
    if (!light) {
        light = new pc.Entity('Light');
        light.addComponent('light', { type: 'directional', intensity: 1.35, castShadows: true });
        light.setEulerAngles(45, 35, 0);
        this.app.root.addChild(light);
    }
    var plane = this.app.root.findByName('Plane');
    if (plane) plane.enabled = false;
    var box = this.app.root.findByName('Box');
    if (box) box.enabled = false;
};

ArMp43EnglishFlashcard.prototype._mat = function (r, g, b, metal) {
    var m = new pc.StandardMaterial();
    m.diffuse = new pc.Color(r, g, b);
    m.metalness = metal ? 0.55 : 0.1;
    m.roughness = metal ? 0.32 : 0.55;
    m.useMetalness = true;
    m.update();
    return m;
};

ArMp43EnglishFlashcard.prototype._part = function (parent, type, pos, scale, col, rot, metal) {
    var e = new pc.Entity(type);
    e.addComponent('render', { type: type });
    e.setLocalPosition(pos[0], pos[1], pos[2]);
    e.setLocalScale(scale[0], scale[1], scale[2]);
    if (rot) e.setLocalEulerAngles(rot[0], rot[1], rot[2]);
    e.render.meshInstances[0].material = this._mat(col[0], col[1], col[2], metal);
    parent.addChild(e);
    return e;
};

ArMp43EnglishFlashcard.prototype._buildCardModel = function () {
    if (this._modelRoot) this._modelRoot.destroy();
    var card = this._cards[this._idx];

    var root = new pc.Entity('CardModel');
    root.setPosition(0, 0.08, -1.15);
    root.setEulerAngles(0, this._yawDeg, 0);
    this.app.root.addChild(root);
    this._modelRoot = root;

    // Podium kartu flashcard tipis
    this._part(root, 'cylinder', [0, -0.02, 0], [0.48, 0.03, 0.48], [0.95, 0.96, 0.98], null, false);

    if (card.type === 'apple') {
        this._part(root, 'sphere', [0, 0.14, 0], [0.24, 0.22, 0.24], card.color);
        this._part(root, 'cylinder', [0, 0.26, 0], [0.022, 0.07, 0.022], [0.38, 0.22, 0.10]);
        this._part(root, 'box', [0.06, 0.27, 0], [0.09, 0.02, 0.04], [0.16, 0.72, 0.26], [0, 0, 22]);
    } else if (card.type === 'car') {
        this._part(root, 'box', [0, 0.09, 0], [0.22, 0.08, 0.42], card.color, null, true);
        this._part(root, 'box', [0, 0.16, -0.02], [0.18, 0.08, 0.22], [0.78, 0.88, 0.98], null, true);
        var wpos = [[-0.12, 0.05, 0.12], [0.12, 0.05, 0.12], [-0.12, 0.05, -0.12], [0.12, 0.05, -0.12]];
        for (var w = 0; w < wpos.length; w++) {
            this._part(root, 'cylinder', wpos[w], [0.08, 0.04, 0.08], [0.12, 0.12, 0.14], [0, 0, 90]);
        }
    } else if (card.type === 'rocket') {
        this._part(root, 'cylinder', [0, 0.20, 0], [0.12, 0.26, 0.12], card.color, null, true);
        this._part(root, 'cone', [0, 0.39, 0], [0.12, 0.13, 0.12], [0.90, 0.18, 0.18]);
        this._part(root, 'box', [0.09, 0.08, 0], [0.08, 0.10, 0.02], [0.90, 0.18, 0.18]);
        this._part(root, 'box', [-0.09, 0.08, 0], [0.08, 0.10, 0.02], [0.90, 0.18, 0.18]);
        this._part(root, 'sphere', [0, 0.22, 0.06], [0.05, 0.05, 0.02], [0.18, 0.65, 0.95]);
    } else if (card.type === 'house') {
        this._part(root, 'box', [0, 0.11, 0], [0.28, 0.20, 0.24], card.color);
        this._part(root, 'cone', [0, 0.27, 0], [0.38, 0.15, 0.34], [0.76, 0.26, 0.18], [0, 45, 0]);
        this._part(root, 'box', [0, 0.06, 0.125], [0.07, 0.11, 0.02], [0.36, 0.20, 0.10]);
    } else if (card.type === 'robot') {
        this._part(root, 'box', [0, 0.12, 0], [0.19, 0.18, 0.13], card.color, null, true);
        this._part(root, 'box', [0, 0.27, 0], [0.15, 0.12, 0.13], [0.80, 0.85, 0.92], null, true);
        this._part(root, 'box', [0, 0.27, 0.068], [0.10, 0.04, 0.015], [0.10, 0.95, 0.85]);
        this._part(root, 'box', [-0.13, 0.13, 0], [0.05, 0.14, 0.05], [0.65, 0.72, 0.82]);
        this._part(root, 'box', [0.13, 0.13, 0], [0.05, 0.14, 0.05], [0.65, 0.72, 0.82]);
    } else {
        this._part(root, 'sphere', [0, 0.18, 0], [0.22, 0.22, 0.22], card.color);
        this._part(root, 'cylinder', [0, 0.18, 0], [0.36, 0.01, 0.36], [0.95, 0.80, 0.42], [18, 0, 22]);
    }
};

ArMp43EnglishFlashcard.prototype.speakWord = function (word) {
    var text = word || this._cards[this._idx].word;
    if ('speechSynthesis' in window) {
        window.speechSynthesis.cancel();
        var utter = new SpeechSynthesisUtterance(text);
        utter.lang = this._accent;
        utter.rate = 0.88; // Pelafalan jelas untuk pembelajaran
        utter.pitch = 1.0;
        window.speechSynthesis.speak(utter);
    }
};

ArMp43EnglishFlashcard.prototype._buildUi = function () {
    var old = document.getElementById('mp43-ui');
    if (old) old.remove();

    var ui = document.createElement('div');
    ui.id = 'mp43-ui';
    ui.style.cssText = 'position:fixed;inset:0;pointer-events:none;z-index:9999;font-family:system-ui,sans-serif;';

    var hud = document.createElement('div');
    hud.style.cssText =
        'position:fixed;top:10px;left:10px;right:10px;max-width:440px;pointer-events:auto;' +
        'background:rgba(15,23,42,0.88);color:#f8fafc;padding:10px 12px;border-radius:10px;' +
        'border:1px solid rgba(56,189,248,0.65);font-size:12px;line-height:1.45;';
    this._hudEl = hud;
    ui.appendChild(hud);

    var quizBox = document.createElement('div');
    quizBox.style.cssText =
        'position:fixed;bottom:70px;left:10px;right:10px;display:flex;flex-wrap:wrap;gap:6px;justify-content:center;pointer-events:auto;';
    this._quizBox = quizBox;
    ui.appendChild(quizBox);

    var bar = document.createElement('div');
    bar.style.cssText =
        'position:fixed;bottom:14px;left:8px;right:8px;display:flex;flex-wrap:wrap;gap:6px;justify-content:center;pointer-events:auto;';
    var self = this;
    var mk = function (txt, bg, fn) {
        var b = document.createElement('button');
        b.textContent = txt;
        b.style.cssText = 'padding:8px 11px;border:0;border-radius:999px;color:#fff;font-weight:700;font-size:11.5px;background:' + bg + ';cursor:pointer;';
        b.addEventListener('click', function (e) { e.stopPropagation(); fn(); });
        return b;
    };

    bar.appendChild(mk('Prev', '#475569', function () { self.stepCard(-1); }));
    bar.appendChild(mk('🔊 Speak', '#0284c7', function () { self.speakWord(); }));
    bar.appendChild(mk('Next', '#475569', function () { self.stepCard(1); }));
    this._btnAccent = mk('en-US', '#7c3aed', function () { self.toggleAccent(); });
    bar.appendChild(this._btnAccent);
    bar.appendChild(mk('Mini Quiz', '#d97706', function () { self.toggleQuiz(); }));
    bar.appendChild(mk('Kamera / 3D', '#0d9488', function () { self.toggleCameraOrOrbit(); }));
    ui.appendChild(bar);

    document.body.appendChild(ui);
    this._uiRoot = ui;
    this._refreshHud();
};

ArMp43EnglishFlashcard.prototype.stepCard = function (delta) {
    this._quizMode = false;
    this._quizBox.innerHTML = '';
    this._idx = (this._idx + delta + this._cards.length) % this._cards.length;
    this._buildCardModel();
    this._refreshHud();
    this.speakWord();
};

ArMp43EnglishFlashcard.prototype.toggleAccent = function () {
    this._accent = this._accent === 'en-US' ? 'en-GB' : 'en-US';
    this._btnAccent.textContent = this._accent;
    this.speakWord();
    this._refreshHud();
};

ArMp43EnglishFlashcard.prototype.toggleQuiz = function () {
    this._quizMode = !this._quizMode;
    this._quizBox.innerHTML = '';
    if (!this._quizMode) { this._refreshHud(); return; }
    this._quizTarget = Math.floor(Math.random() * this._cards.length);
    this._idx = this._quizTarget;
    this._buildCardModel();
    this.speakWord(this._cards[this._quizTarget].word);

    var self = this;
    for (var i = 0; i < this._cards.length; i++) {
        (function (ci, card) {
            var b = document.createElement('button');
            b.textContent = card.word;
            b.style.cssText = 'padding:7px 11px;border:1px solid #38bdf8;border-radius:8px;background:#0f172a;color:#e0f2fe;font-weight:700;cursor:pointer;';
            b.addEventListener('click', function (e) {
                e.stopPropagation();
                if (ci === self._quizTarget) {
                    self._score += 10;
                    self.speakWord('Correct! ' + card.word);
                    self._quizMode = false;
                    self._quizBox.innerHTML = '';
                } else {
                    self.speakWord('Try again');
                }
                self._refreshHud();
            });
            self._quizBox.appendChild(b);
        })(i, this._cards[i]);
    }
    this._refreshHud();
};

ArMp43EnglishFlashcard.prototype.toggleCameraOrOrbit = function () {
    if (this._mode === 'CAMERA_FALLBACK') {
        if (this._stream) { var t = this._stream.getTracks(); for (var i = 0; i < t.length; i++) t[i].stop(); this._stream = null; }
        if (this._videoEl) { this._videoEl.remove(); this._videoEl = null; }
        this._mode = 'ORBIT_3D';
        if (this.entity.camera) this.entity.camera.clearColor = new pc.Color(0.93, 0.96, 1.0, 1.0);
    } else {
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
                .catch(function () { self._mode = 'ORBIT_3D'; });
        }
    }
    this._refreshHud();
};

ArMp43EnglishFlashcard.prototype._bindTouch = function () {
    var self = this, dragging = false, lx = 0;
    var down = function (e) { if (e.target.tagName !== 'BUTTON') { dragging = true; lx = e.clientX; } };
    var move = function (e) { if (!dragging || !self._modelRoot) return; self._yawDeg += (e.clientX - lx) * 0.6; lx = e.clientX; };
    var up = function () { dragging = false; };
    window.addEventListener('pointerdown', down);
    window.addEventListener('pointermove', move);
    window.addEventListener('pointerup', up);
    this.on('destroy', function () {
        window.removeEventListener('pointerdown', down);
        window.removeEventListener('pointermove', move);
        window.removeEventListener('pointerup', up);
        if (self._uiRoot) self._uiRoot.remove();
        if (self._stream) { var t = self._stream.getTracks(); for (var i = 0; i < t.length; i++) t[i].stop(); }
        if (self._videoEl) self._videoEl.remove();
    });
};

ArMp43EnglishFlashcard.prototype._refreshHud = function () {
    if (!this._hudEl) return;
    var c = this._cards[this._idx];
    var wordLine = this._quizMode
        ? '❓ TEBAK KATA YANG DIUCAPKAN! (Skor: ' + this._score + ')'
        : '<b style="font-size:15px;color:#38bdf8;">' + c.word + '</b> ' + c.ipa + ' — <i>' + c.id + '</i> (Skor: ' + this._score + ')';
    this._hudEl.innerHTML =
        '<b>NO.43 AR FLASHCARD BAHASA INGGRIS 3D | ' + this.namaMahasiswa + ' (' + this.nimMahasiswa + ')</b><br>' +
        wordLine + '<br>Aksen: ' + this._accent + ' | Mode: ' + this._mode;
};

ArMp43EnglishFlashcard.prototype.update = function (dt) {
    this._yawDeg += dt * 18;
    if (this._modelRoot) this._modelRoot.setEulerAngles(0, this._yawDeg, 0);
};
