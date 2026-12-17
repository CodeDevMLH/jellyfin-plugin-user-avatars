/**
 * Jellyfin User Avatars Enhanced
 */
(function () {
    'use strict';

    if (window.userAvatarsLoaded) {
        console.warn('[UserAvatars] Client script already loaded, skipping duplicate execution.');
        return;
    }
    window.userAvatarsLoaded = true;

    const API_BASE = '/UserAvatars';
    const MODAL_ID = 'userAvatarsModalContainer';
    const TRIGGER_BTN_ID = 'btnUserAvatarsTrigger';

    // Internationalization (i18n)
    const TRANSLATIONS = {
        en: {
            title: 'Choose Your Avatar',
            searchPlaceholder: 'Search avatars...',
            allCategories: 'All',
            randomBtn: 'Random',
            uploadBtn: 'Upload Image',
            cancelBtn: 'Cancel',
            applyBtn: 'Set as Avatar',
            applyingBtn: 'Applying...',
            noAvatarsFound: 'No avatars found',
            tryDifferentSearch: 'Try a different search term or category',
            loading: 'Loading avatars...',
            successApplied: 'Avatar updated successfully!',
            errorApplied: 'Failed to update avatar: ',
            uploadSuccess: 'Avatar uploaded successfully!',
            uploadFailed: 'Upload failed: ',
            triggerButton: 'Choose from Gallery',
            selected: 'Selected'
        },
        de: {
            title: 'Profilbild auswählen',
            searchPlaceholder: 'Avatare durchsuchen...',
            allCategories: 'Alle',
            randomBtn: 'Zufällig',
            uploadBtn: 'Bild hochladen',
            cancelBtn: 'Abbrechen',
            applyBtn: 'Als Avatar festlegen',
            applyingBtn: 'Wird angewendet...',
            noAvatarsFound: 'Keine Avatare gefunden',
            tryDifferentSearch: 'Versuche einen anderen Suchbegriff oder eine andere Kategorie',
            loading: 'Avatare werden geladen...',
            successApplied: 'Profilbild erfolgreich aktualisiert!',
            errorApplied: 'Fehler beim Aktualisieren des Profilbildes: ',
            uploadSuccess: 'Avatar erfolgreich hochgeladen!',
            uploadFailed: 'Fehler beim Hochladen: ',
            triggerButton: 'Avatar auswählen',
            selected: 'Ausgewählt'
        },
        es: {
            title: 'Elegir tu avatar',
            searchPlaceholder: 'Buscar avatares...',
            allCategories: 'Todos',
            randomBtn: 'Aleatorio',
            uploadBtn: 'Subir imagen',
            cancelBtn: 'Cancelar',
            applyBtn: 'Establecer como avatar',
            applyingBtn: 'Aplicando...',
            noAvatarsFound: 'No se encontraron avatares',
            tryDifferentSearch: 'Intenta con otro término o categoría',
            loading: 'Cargando avatares...',
            successApplied: '¡Avatar actualizado con éxito!',
            errorApplied: 'Error al actualizar el avatar: ',
            uploadSuccess: '¡Avatar subido con éxito!',
            uploadFailed: 'Error al subir: ',
            triggerButton: 'Elegir avatar',
            selected: 'Seleccionado'
        },
        fr: {
            title: 'Choisir votre avatar',
            searchPlaceholder: 'Rechercher des avatars...',
            allCategories: 'Tous',
            randomBtn: 'Aléatoire',
            uploadBtn: 'Téléverser',
            cancelBtn: 'Annuler',
            applyBtn: 'Définir comme avatar',
            applyingBtn: 'Application...',
            noAvatarsFound: 'Aucun avatar trouvé',
            tryDifferentSearch: 'Essayez un autre terme de recherche ou catégorie',
            loading: 'Chargement des avatars...',
            successApplied: 'Avatar mis à jour avec succès !',
            errorApplied: 'Échec de la mise à jour de l\'avatar : ',
            uploadSuccess: 'Avatar téléversé avec succès !',
            uploadFailed: 'Échec du téléversement : ',
            triggerButton: 'Choisir un avatar',
            selected: 'Sélectionné'
        },
        it: {
            title: 'Scegli il tuo avatar',
            searchPlaceholder: 'Cerca avatar...',
            allCategories: 'Tutti',
            randomBtn: 'Casuale',
            uploadBtn: 'Carica immagine',
            cancelBtn: 'Annulla',
            applyBtn: 'Imposta come avatar',
            applyingBtn: 'Applicazione in corso...',
            noAvatarsFound: 'Nessun avatar trovato',
            tryDifferentSearch: 'Prova con un termine o una categoria diversa',
            loading: 'Caricamento avatar in corso...',
            successApplied: 'Avatar aggiornato con successo!',
            errorApplied: 'Impossibile aggiornare l\'avatar: ',
            uploadSuccess: 'Avatar caricato con successo!',
            uploadFailed: 'Errore durante il caricamento: ',
            triggerButton: 'Scegli avatar',
            selected: 'Selezionato'
        }
    };

    function detectLanguage() {
        const candidates = [];

        // Check <html lang="..."> set by Jellyfin Web
        const htmlLang = document.documentElement.getAttribute('lang');
        if (htmlLang) {
            candidates.push(htmlLang);
        }

        // Check Jellyfin localStorage language keys (userId, deviceId, generic)
        try {
            if (typeof ApiClient !== 'undefined') {
                const userId = typeof ApiClient.getCurrentUserId === 'function' ? ApiClient.getCurrentUserId() : null;
                if (userId && userId !== 'Not Found') {
                    const userVal = localStorage.getItem(`${userId}-language`);
                    if (userVal) candidates.push(userVal);
                }
                const deviceId = typeof ApiClient.deviceId === 'function' ? ApiClient.deviceId() : null;
                if (deviceId) {
                    const deviceVal = localStorage.getItem(`${deviceId}-language`);
                    if (deviceVal) candidates.push(deviceVal);
                }
            }
            const genericVal = localStorage.getItem('language');
            if (genericVal) candidates.push(genericVal);
        } catch (_) { }

        // Browser navigator language fallback
        const navLang = navigator.language || navigator.userLanguage;
        if (navLang) {
            candidates.push(navLang);
        }

        for (const raw of candidates) {
            const code = String(raw).toLowerCase().split(/[-_]/)[0];
            if (TRANSLATIONS[code]) {
                return code;
            }
        }

        return 'en';
    }

    let currentLang = detectLanguage();
    let t = TRANSLATIONS[currentLang];

    function syncLanguage() {
        const detected = detectLanguage();
        if (detected !== currentLang) {
            currentLang = detected;
            t = TRANSLATIONS[currentLang];
            const existingModal = document.getElementById(MODAL_ID);
            if (existingModal) {
                existingModal.remove();
            }
            const existingBtn = document.getElementById(TRIGGER_BTN_ID);
            if (existingBtn) {
                const span = existingBtn.querySelector('span');
                if (span) {
                    span.textContent = t.triggerButton || 'Choose Avatar';
                }
            }
        }
    }

    // State Management
    let allAvatars = [];
    let filteredAvatars = [];
    let selectedAvatar = null;
    let selectedCategory = '';
    let searchQuery = '';
    let targetUserId = null;
    let imageObserver = null;

    // API Helper
    function getAuthHeaders(extraHeaders = {}) {
        const headers = { ...extraHeaders };
        if (typeof ApiClient !== 'undefined' && ApiClient.accessToken) {
            headers['Authorization'] = 'MediaBrowser Token="' + ApiClient.accessToken() + '"';
        }
        return headers;
    }

    async function fetchAvatars() {
        if (typeof ApiClient === 'undefined') return [];
        const url = ApiClient.getUrl(API_BASE + '/Avatars');
        const response = await fetch(url, { headers: getAuthHeaders() });
        if (!response.ok) {
            throw new Error('HTTP ' + response.status);
        }
        return await response.json();
    }

    async function setAvatarOnServer(avatarId, userId) {
        const url = ApiClient.getUrl(API_BASE + '/SetAvatar');
        const effectiveUserId = userId || (typeof ApiClient !== 'undefined' && ApiClient.getCurrentUserId ? ApiClient.getCurrentUserId() : null);
        const body = { avatarId: avatarId };
        if (effectiveUserId) {
            body.userId = effectiveUserId;
        }

        const response = await fetch(url, {
            method: 'POST',
            headers: getAuthHeaders({ 'Content-Type': 'application/json' }),
            body: JSON.stringify(body)
        });

        if (!response.ok) {
            const errText = await response.text();
            throw new Error(errText || 'HTTP ' + response.status);
        }
        return await response.json();
    }

    async function uploadCustomAvatar(file) {
        const url = ApiClient.getUrl(API_BASE + '/Upload');
        const formData = new FormData();
        formData.append('file', file);

        const response = await fetch(url, {
            method: 'POST',
            headers: getAuthHeaders(),
            body: formData
        });

        if (!response.ok) {
            const errText = await response.text();
            throw new Error(errText || 'Upload failed');
        }
        return await response.json();
    }

    // UI Helpers
    function escapeHtml(str) {
        return String(str || '')
            .replace(/&/g, '&amp;')
            .replace(/</g, '&lt;')
            .replace(/>/g, '&gt;')
            .replace(/"/g, '&quot;')
            .replace(/'/g, '&#39;');
    }

    function showNotification(message, isError = false) {
        if (typeof Dashboard !== 'undefined' && Dashboard.alert) {
            try {
                Dashboard.alert({ message: message, title: isError ? 'Error' : 'User Avatars' });
                return;
            } catch (_) { }
        }
        alert(message);
    }

    // Modal Creation & Lifecycle
    function createModal() {
        if (document.getElementById(MODAL_ID)) return;

        const container = document.createElement('div');
        container.id = MODAL_ID;
        container.innerHTML = `
            <div class="useravatars-backdrop" id="userAvatarsBackdrop">
                <div class="useravatars-dialog" role="dialog" aria-labelledby="userAvatarsTitle">
                    
                    <!-- Header -->
                    <div class="useravatars-header">
                        <div class="useravatars-title-group">
                            <img src="${ApiClient.getUrl(API_BASE + '/Resources/assets/logo.png')}" class="useravatars-logo" alt="Logo" />
                            <h2 class="useravatars-title" id="userAvatarsTitle">${escapeHtml(t.title)}</h2>
                            <span class="useravatars-count-badge" id="userAvatarsCountBadge">0</span>
                        </div>
                        <button type="button" class="useravatars-btn-close" id="userAvatarsCloseBtn" title="${escapeHtml(t.cancelBtn)}">
                            <span class="material-icons close"></span>
                        </button>
                    </div>

                    <!-- Toolbar / Search / Category Pills -->
                    <div class="useravatars-toolbar">
                        <div class="useravatars-search-row">
                            <div class="useravatars-search-box">
                                <span class="material-icons useravatars-search-icon">search</span>
                                <input type="text" id="userAvatarsSearchInput" class="useravatars-search-input" placeholder="${escapeHtml(t.searchPlaceholder)}" autocomplete="off" />
                                <button type="button" id="userAvatarsSearchClear" class="useravatars-search-clear">
                                    <span class="material-icons close"></span>
                                </button>
                            </div>
                        </div>
                        <div class="useravatars-categories-row" id="userAvatarsCategoryPills">
                            <!-- Category Pills injected here -->
                        </div>
                    </div>

                    <!-- Body / Grid -->
                    <div class="useravatars-body" id="userAvatarsBody">
                        <div class="useravatars-grid" id="userAvatarsGrid"></div>
                    </div>

                    <!-- Footer -->
                    <div class="useravatars-footer">
                        <div class="useravatars-footer-left">
                            <button type="button" class="useravatars-btn useravatars-btn-random" id="userAvatarsRandomBtn">
                                <span class="material-icons shuffle"></span>
                                <span>${escapeHtml(t.randomBtn)}</span>
                            </button>
                            <input type="file" id="userAvatarsFileInput" class="useravatars-hidden-input" accept="image/jpeg,image/png,image/webp,image/gif,.zip" />
                            <button type="button" class="useravatars-btn useravatars-btn-secondary" id="userAvatarsUploadTriggerBtn">
                                <span class="material-icons file_upload"></span>
                                <span>${escapeHtml(t.uploadBtn)}</span>
                            </button>
                        </div>
                        <div class="useravatars-footer-right">
                            <button type="button" class="useravatars-btn useravatars-btn-secondary" id="userAvatarsCancelBtn">
                                ${escapeHtml(t.cancelBtn)}
                            </button>
                            <button type="button" class="useravatars-btn useravatars-btn-primary" id="userAvatarsApplyBtn" disabled>
                                ${escapeHtml(t.applyBtn)}
                            </button>
                        </div>
                    </div>
                </div>
            </div>
        `;

        document.body.appendChild(container);

        // Attach Event Listeners
        const backdrop = document.getElementById('userAvatarsBackdrop');
        const closeBtn = document.getElementById('userAvatarsCloseBtn');
        const cancelBtn = document.getElementById('userAvatarsCancelBtn');
        const applyBtn = document.getElementById('userAvatarsApplyBtn');
        const randomBtn = document.getElementById('userAvatarsRandomBtn');
        const searchInput = document.getElementById('userAvatarsSearchInput');
        const searchClear = document.getElementById('userAvatarsSearchClear');
        const uploadTriggerBtn = document.getElementById('userAvatarsUploadTriggerBtn');
        const fileInput = document.getElementById('userAvatarsFileInput');

        closeBtn.onclick = closeModal;
        cancelBtn.onclick = closeModal;
        backdrop.onclick = function (e) {
            if (e.target === backdrop) closeModal();
        };

        applyBtn.onclick = handleApplyAvatar;
        randomBtn.onclick = handleRandomAvatar;

        searchInput.oninput = function () {
            searchQuery = searchInput.value.trim().toLowerCase();
            searchClear.style.display = searchQuery ? 'block' : 'none';
            filterAndRenderAvatars();
        };

        searchClear.onclick = function () {
            searchInput.value = '';
            searchQuery = '';
            searchClear.style.display = 'none';
            searchInput.focus();
            filterAndRenderAvatars();
        };

        uploadTriggerBtn.onclick = function () {
            fileInput.click();
        };

        fileInput.onchange = handleFileUpload;

        // Lazy image observer
        if ('IntersectionObserver' in window) {
            imageObserver = new IntersectionObserver((entries, observer) => {
                entries.forEach(entry => {
                    if (entry.isIntersecting) {
                        const img = entry.target;
                        const dataSrc = img.getAttribute('data-src');
                        if (dataSrc) {
                            img.src = dataSrc;
                            img.onload = () => img.classList.add('loaded');
                            observer.unobserve(img);
                        }
                    }
                });
            }, { rootMargin: '100px' });
        }
    }

    async function openModal() {
        syncLanguage();
        createModal();
        const backdrop = document.getElementById('userAvatarsBackdrop');
        if (!backdrop) return;

        backdrop.style.display = 'flex';
        requestAnimationFrame(() => {
            backdrop.classList.add('active');
        });

        document.body.style.overflow = 'hidden';

        // Reset state
        selectedAvatar = null;
        searchQuery = '';
        selectedCategory = '';
        const searchInput = document.getElementById('userAvatarsSearchInput');
        if (searchInput) searchInput.value = '';
        document.getElementById('userAvatarsSearchClear').style.display = 'none';
        updateApplyButton();

        // Resolve target user
        try {
            const hash = window.location.hash || '';
            const searchPart = hash.includes('?') ? hash.split('?')[1] : window.location.search.substring(1);
            const params = new URLSearchParams(searchPart);
            targetUserId = params.get('userId') || (typeof ApiClient !== 'undefined' && ApiClient.getCurrentUserId ? ApiClient.getCurrentUserId() : null);
        } catch (_) {
            targetUserId = (typeof ApiClient !== 'undefined' && ApiClient.getCurrentUserId ? ApiClient.getCurrentUserId() : null);
        }

        // Check if user uploads are permitted
        try {
            const cfgRes = await fetch(ApiClient.getUrl(API_BASE + '/Config'), {
                headers: getAuthHeaders()
            });
            if (cfgRes.ok) {
                const cfg = await cfgRes.json();
                const uploadBtn = document.getElementById('userAvatarsUploadTriggerBtn');
                if (uploadBtn) {
                    uploadBtn.style.display = (cfg.AllowUserUploads !== false) ? 'inline-flex' : 'none';
                }
            }
        } catch (_) { }

        // Load avatars from API
        await loadAvatars();
    }

    function closeModal() {
        const backdrop = document.getElementById('userAvatarsBackdrop');
        if (backdrop) {
            backdrop.classList.remove('active');
            setTimeout(() => {
                backdrop.style.display = 'none';
                document.body.style.overflow = '';
            }, 200);
        }
        selectedAvatar = null;
    }

    async function loadAvatars() {
        const grid = document.getElementById('userAvatarsGrid');
        grid.innerHTML = `<div class="useravatars-empty-state"><span class="material-icons useravatars-empty-icon">hourglass_empty</span><p>${escapeHtml(t.loading)}</p></div>`;

        try {
            allAvatars = await fetchAvatars();
            renderCategoryPills();
            filterAndRenderAvatars();
        } catch (error) {
            console.error('[UserAvatars] Failed to load avatars', error);
            grid.innerHTML = `<div class="useravatars-empty-state"><span class="material-icons useravatars-empty-icon" style="color:#f44336;">error_outline</span><p>${escapeHtml(t.noAvatarsFound)}</p></div>`;
        }
    }

    function renderCategoryPills() {
        const pillsContainer = document.getElementById('userAvatarsCategoryPills');
        if (!pillsContainer) return;

        const categories = new Set();
        allAvatars.forEach(a => {
            if (a.Category && a.Category.trim()) {
                categories.add(a.Category.trim());
            }
        });

        const sortedCategories = Array.from(categories).sort((a, b) => a.localeCompare(b));

        let html = `<button type="button" class="useravatars-cat-pill ${selectedCategory === '' ? 'active' : ''}" data-category="">${escapeHtml(t.allCategories)}</button>`;

        sortedCategories.forEach(cat => {
            const isActive = selectedCategory.toLowerCase() === cat.toLowerCase();
            html += `<button type="button" class="useravatars-cat-pill ${isActive ? 'active' : ''}" data-category="${escapeHtml(cat)}">${escapeHtml(cat)}</button>`;
        });

        pillsContainer.innerHTML = html;

        pillsContainer.querySelectorAll('.useravatars-cat-pill').forEach(btn => {
            btn.onclick = function () {
                selectedCategory = this.getAttribute('data-category') || '';
                pillsContainer.querySelectorAll('.useravatars-cat-pill').forEach(p => p.classList.remove('active'));
                this.classList.add('active');
                filterAndRenderAvatars();
            };
        });
    }

    function filterAndRenderAvatars() {
        const grid = document.getElementById('userAvatarsGrid');
        const countBadge = document.getElementById('userAvatarsCountBadge');
        if (!grid) return;

        filteredAvatars = allAvatars.filter(avatar => {
            const matchesCat = !selectedCategory || (avatar.Category && avatar.Category.toLowerCase() === selectedCategory.toLowerCase());
            const matchesSearch = !searchQuery ||
                (avatar.Name && avatar.Name.toLowerCase().includes(searchQuery)) ||
                (avatar.Category && avatar.Category.toLowerCase().includes(searchQuery));
            return matchesCat && matchesSearch;
        });

        if (countBadge) {
            countBadge.textContent = filteredAvatars.length;
        }

        if (filteredAvatars.length === 0) {
            grid.innerHTML = `
                <div class="useravatars-empty-state" style="grid-column: 1 / -1;">
                    <span class="material-icons useravatars-empty-icon">search_off</span>
                    <h3 style="margin: 0 0 0.5rem; color: #fff;">${escapeHtml(t.noAvatarsFound)}</h3>
                    <p style="margin: 0; font-size: 0.9rem;">${escapeHtml(t.tryDifferentSearch)}</p>
                </div>
            `;
            return;
        }

        let html = '';
        filteredAvatars.forEach(avatar => {
            const isSelected = selectedAvatar && selectedAvatar.Id === avatar.Id;
            const imgUrl = ApiClient.getUrl(avatar.Url || `${API_BASE}/Image/${avatar.Id}`);

            html += `
                <div class="useravatars-item ${isSelected ? 'selected' : ''}" data-id="${escapeHtml(avatar.Id)}" title="${escapeHtml(avatar.Name)}">
                    <div class="useravatars-img-wrapper">
                        <img class="useravatars-img" data-src="${escapeHtml(imgUrl)}" alt="${escapeHtml(avatar.Name)}" />
                        ${isSelected ? `<span class="material-icons useravatars-selected-check">check</span>` : ''}
                    </div>
                    <span class="useravatars-name">${escapeHtml(avatar.Name)}</span>
                </div>
            `;
        });

        grid.innerHTML = html;

        // Register items for click & lazy loading
        grid.querySelectorAll('.useravatars-item').forEach(item => {
            const avatarId = item.getAttribute('data-id');
            const avatarObj = allAvatars.find(a => a.Id === avatarId);

            item.onclick = function () {
                selectAvatar(avatarObj);
            };

            const img = item.querySelector('.useravatars-img');
            if (img) {
                if (imageObserver) {
                    imageObserver.observe(img);
                } else {
                    img.src = img.getAttribute('data-src');
                    img.onload = () => img.classList.add('loaded');
                }
            }
        });
    }

    function selectAvatar(avatarObj) {
        selectedAvatar = avatarObj;
        const grid = document.getElementById('userAvatarsGrid');
        if (!grid) return;

        grid.querySelectorAll('.useravatars-item').forEach(item => {
            const isMatch = item.getAttribute('data-id') === avatarObj.Id;
            item.classList.toggle('selected', isMatch);

            const wrapper = item.querySelector('.useravatars-img-wrapper');
            const existingCheck = wrapper.querySelector('.useravatars-selected-check');
            if (isMatch && !existingCheck) {
                const check = document.createElement('span');
                check.className = 'material-icons useravatars-selected-check';
                check.textContent = 'check';
                wrapper.appendChild(check);
            } else if (!isMatch && existingCheck) {
                existingCheck.remove();
            }
        });

        updateApplyButton();
    }

    function updateApplyButton() {
        const applyBtn = document.getElementById('userAvatarsApplyBtn');
        if (applyBtn) {
            applyBtn.disabled = !selectedAvatar;
        }
    }

    // Actions: Apply, Random, Upload
    async function handleApplyAvatar() {
        if (!selectedAvatar) return;

        const applyBtn = document.getElementById('userAvatarsApplyBtn');
        applyBtn.disabled = true;
        applyBtn.textContent = t.applyingBtn;

        try {
            await setAvatarOnServer(selectedAvatar.Id, targetUserId);

            // Update UI images in current page without full reload
            const avatarUrl = ApiClient.getUrl(`${API_BASE}/Image/${selectedAvatar.Id}`) + '?t=' + Date.now();
            updateProfileImagesInDom(avatarUrl);

            closeModal();
            showNotification(t.successApplied);
        } catch (error) {
            console.error('[UserAvatars] Failed to apply avatar', error);
            showNotification(t.errorApplied + (error.message || error), true);
            applyBtn.disabled = false;
            applyBtn.textContent = t.applyBtn;
        }
    }

    function handleRandomAvatar() {
        const pool = filteredAvatars.length > 0 ? filteredAvatars : allAvatars;
        if (pool.length === 0) return;

        if ('vibrate' in navigator) {
            try { navigator.vibrate(50); } catch (_) { }
        }

        const randomIndex = Math.floor(Math.random() * pool.length);
        const randomAvatar = pool[randomIndex];
        selectAvatar(randomAvatar);

        // Scroll into view & add flash animation
        const itemEl = document.querySelector(`.useravatars-item[data-id="${randomAvatar.Id}"]`);
        if (itemEl) {
            itemEl.scrollIntoView({ behavior: 'smooth', block: 'center', inline: 'center' });
            const wrapper = itemEl.querySelector('.useravatars-img-wrapper');
            if (wrapper) {
                wrapper.classList.remove('useravatars-flash');
                void wrapper.offsetWidth;
                wrapper.classList.add('useravatars-flash');
                setTimeout(() => wrapper.classList.remove('useravatars-flash'), 1200);
            }
        }
    }

    async function handleFileUpload(e) {
        const files = e.target.files;
        if (!files || files.length === 0) return;

        const file = files[0];
        try {
            const result = await uploadCustomAvatar(file);
            showNotification(t.uploadSuccess + ` (${result.count || 1} image(s))`);
            // Refresh list
            await loadAvatars();
        } catch (error) {
            console.error('[UserAvatars] Upload failed', error);
            showNotification(t.uploadFailed + (error.message || error), true);
        } finally {
            e.target.value = '';
        }
    }

    function updateProfileImagesInDom(newImageUrl) {
        // Jellyfin User Profile image element (#image)
        const userImageDiv = document.querySelector('#userProfilePage #image, .userProfilePage #image, #image');
        if (userImageDiv) {
            userImageDiv.style.backgroundImage = `url("${newImageUrl}")`;
        }

        // Header user button (.headerUserButtonRound)
        document.querySelectorAll('.headerUserButtonRound, .headerUserButton').forEach(btn => {
            btn.style.backgroundImage = `url("${newImageUrl}")`;
        });

        // Hide Add Image button and show Delete Image button if present
        const btnAddImage = document.getElementById('btnAddImage');
        const btnDeleteImage = document.getElementById('btnDeleteImage');
        if (btnAddImage) btnAddImage.classList.add('hide');
        if (btnDeleteImage) btnDeleteImage.classList.remove('hide');
    }

    // DOM Button Injection
    function injectProfileButton() {
        syncLanguage();
        if (document.getElementById(TRIGGER_BTN_ID)) return;

        const hash = window.location.hash || '';
        const path = window.location.pathname || '';
        const isUserPage = hash.includes('userprofile')
            || hash.includes('userprofilesettings')
            || hash.includes('useredit')
            || hash.includes('mypreferencesmenu')
            || path.includes('user')
            || !!document.querySelector('.userProfileSettingsPage, .userProfilePage, .userEditPage, #userProfilePage, #userProfileSettingsPage, #userEditPage, .selectImageContainer');

        if (!isUserPage) return;

        // Determine target userId if editing another user's profile
        try {
            const searchPart = hash.includes('?') ? hash.split('?')[1] : window.location.search.substring(1);
            const params = new URLSearchParams(searchPart);
            targetUserId = params.get('userId') || null;
        } catch (_) {
            targetUserId = null;
        }

        // Possible insertion targets in Jellyfin Web
        const candidates = [
            '#btnDeleteImage',
            '#btnAddImage',
            '.selectImageContainer',
            '.imageEditorContainer',
            '.userProfileSettingsPage .detailSection',
            '.userProfilePage .detailSection',
            '.userEditPage .detailSection',
            '#userProfilePage .detailSection',
            '.userProfileSettingsPage',
            '.userProfilePage',
            '.userEditPage'
        ];

        let targetEl = null;
        for (const selector of candidates) {
            targetEl = document.querySelector(selector);
            if (targetEl) break;
        }

        if (!targetEl) return;

        const btn = document.createElement('button');
        btn.id = TRIGGER_BTN_ID;
        btn.type = 'button';
        btn.setAttribute('is', 'emby-button');
        btn.className = 'raised button-alt block emby-button useravatars-trigger-btn';
        btn.style.marginTop = '1em';
        btn.style.marginBottom = '0.5em';
        btn.style.display = 'inline-flex';
        btn.style.alignItems = 'center';
        btn.style.justifyContent = 'center';
        btn.style.gap = '0.6em';
        btn.style.width = '100%';
        btn.style.maxWidth = '300px';
        btn.innerHTML = `
            <svg style="width: 20px; height: 20px; fill: currentColor; flex-shrink: 0;" viewBox="0 0 24 24">
                <path d="M12 12c2.21 0 4-1.79 4-4s-1.79-4-4-4-4 1.79-4 4 1.79 4 4 4zm0 2c-2.67 0-8 1.34-8 4v2h16v-2c0-2.66-5.33-4-8-4z"/>
            </svg>
            <span>${escapeHtml(t.triggerButton || 'Choose Avatar')}</span>
        `;
        btn.onclick = function (e) {
            e.preventDefault();
            openModal();
        };

        if (targetEl.id === 'btnDeleteImage' || targetEl.id === 'btnAddImage') {
            targetEl.parentElement.appendChild(btn);
        } else {
            targetEl.appendChild(btn);
        }

        console.log('[UserAvatars] Injected trigger button on user profile page');
    }

    // Initialization
    function init() {
        console.log('[UserAvatars] Initializing client script...');

        const checkRoute = () => {
            injectProfileButton();
            setTimeout(injectProfileButton, 100);
            setTimeout(injectProfileButton, 350);
            setTimeout(injectProfileButton, 800);
        };

        window.addEventListener('hashchange', checkRoute);
        document.addEventListener('viewshow', checkRoute);
        window.addEventListener('popstate', checkRoute);

        // Observer for modern SPA transitions
        const observer = new MutationObserver((mutations) => {
            if (document.getElementById(TRIGGER_BTN_ID)) return;
            for (const mutation of mutations) {
                if (mutation.addedNodes.length > 0) {
                    injectProfileButton();
                    break;
                }
            }
        });

        observer.observe(document.body, { childList: true, subtree: true });
        checkRoute();
    }

    function checkReady() {
        if (typeof ApiClient !== 'undefined') {
            init();
        } else {
            setTimeout(checkReady, 100);
        }
    }

    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', checkReady);
    } else {
        checkReady();
    }
})();
