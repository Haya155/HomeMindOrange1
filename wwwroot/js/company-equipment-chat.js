(() => {
    'use strict';
    const normalize = value => String(value || '').trim().toLowerCase().replace(/[أإآ]/g, 'ا').replace(/ى/g, 'ي').replace(/ة/g, 'ه').replace(/[\u064b-\u065f\u0670\u0640]/g, '');
    const isAddIntent = value => /\b(?:add|register)\s+(?:(?:a|an|new|company)\s+)*(?:device|appliance|equipment|asset)\b/i.test(value) ||
        /(?:اضافه|اضف|اضيف|ضيف|تضيف|سجل).*(?:جهاز|اصل|معده|غساله|ثلاجه|مكيف)/.test(normalize(value));
    const isCancel = value => /^(cancel(?: addition)?|الغاء(?: الاضافه)?|الغي(?: الاضافه)?|الغ|تراجع)$/.test(normalize(value));
    const isSkip = value => /^(skip|تخطي|تجاوز|لا اعرف|مش عارف|غير معروف)$/.test(normalize(value));
    const isConfirm = value => /^(confirm|confirm save|save|yes|تاكيد|اكد|احفظ|حفظ|نعم)$/.test(normalize(value));
    function matchOption(value, options) {
        const text = normalize(value);
        const found = options.filter(option => String(option.id) === text || normalize(option.name) === text);
        return found.length === 1 ? found[0] : null;
    }
    function parseAmount(value) {
        let text = String(value).trim().replace(/[٠-٩۰-۹]/g, c => String(c.charCodeAt(0) - (c <= '٩' ? 0x660 : 0x6f0)));
        text = text.replace(/\b(?:JOD|JD)\b|دينار(?:\s*أردني)?/gi, '').trim().replace(/٫/g, '.');
        text = text.replace(/\d{1,3}(?:[,٬]\d{3})+(?!\d)/g, n => n.replace(/[,٬]/g, '')).replace(/,/g, '.');
        if (!/^\d+(?:\.\d{1,2})?$/.test(text)) return null;
        const amount = Number(text);
        return Number.isFinite(amount) && amount <= 999999999 ? amount : null;
    }
    function validDate(value) {
        if (!/^\d{4}-\d{2}-\d{2}$/.test(value)) return false;
        const date = new Date(value + 'T00:00:00Z');
        return Number.isFinite(date.getTime()) && date.toISOString().slice(0, 10) === value;
    }
    // Pure rules are also exercised by the optional Node regression check.
    if (typeof module !== 'undefined' && module.exports) module.exports = { normalize, isAddIntent, isCancel, isSkip, isConfirm, matchOption, parseAmount, validDate };
    if (typeof document === 'undefined') return;
    if (document.body.dataset.chatRole !== 'Company' || document.body.dataset.workMode !== 'true') return;
    const form = document.getElementById('chatForm');
    const input = document.getElementById('chatInput');
    const messages = document.getElementById('chatMessages');
    const startButton = document.querySelector('[data-company-add-device]');
    if (!form || !input || !messages || !startButton) return;
    const ar = document.documentElement.lang.startsWith('ar');
    const t = (en, arabic) => ar ? arabic : en;
    let step = '', draft = {}, catalog = null, previewToken = null, choicePanel = null, busy = false, uncertain = false;
    let disabledShortcuts = [];
    const fields = [
        ['internalLocation', t('Where is it inside the branch? For example, kitchen. Type skip if unknown.', 'وين الجهاز داخل الفرع؟ مثل المطبخ. اكتب تخطي إذا ما بتعرف.'), 'text', 150],
        ['modelNumber', t('Model number? Type skip if unknown.', 'شو رقم الموديل؟ اكتب تخطي إذا ما بتعرف.'), 'text', 150],
        ['serialNumber', t('Serial number? Type skip if unknown.', 'شو الرقم التسلسلي؟ اكتب تخطي إذا ما بتعرف.'), 'text', 150],
        ['purchaseDate', t('Purchase date (YYYY-MM-DD)? Type skip if unknown.', 'شو تاريخ الشراء؟ بصيغة YYYY-MM-DD، أو اكتب تخطي.'), 'purchaseDate'],
        ['purchasePrice', t('Original purchase price in JOD? Type skip if unknown.', 'كم سعر الشراء الأصلي بالدينار؟ أو اكتب تخطي.'), 'amount'],
        ['warrantyEndDate', t('Warranty end date (YYYY-MM-DD)? Type skip if unknown.', 'متى بينتهي الضمان؟ بصيغة YYYY-MM-DD، أو اكتب تخطي.'), 'warrantyDate'],
        ['notes', t('Any notes? Type skip if none.', 'في ملاحظات؟ اكتب تخطي إذا ما في.'), 'text', 2000]
    ];
    function bubble(text, user = false) {
        const node = document.createElement('div'); node.className = 'chat-message ' + (user ? 'user' : 'assistant');
        const avatar = document.createElement('div'); avatar.className = 'chat-avatar';
        const icon = document.createElement('i'); icon.className = user ? 'bi bi-person-fill' : 'bi bi-cpu'; icon.setAttribute('aria-hidden', 'true'); avatar.append(icon);
        const body = document.createElement('div'); body.className = 'chat-bubble';
        const name = document.createElement('strong'); name.textContent = user ? t('You', 'أنت') : t('HOMEmind assistant', 'مساعد HOMEmind');
        const p = document.createElement('p'); p.dir = 'auto'; p.textContent = text; body.append(name, p); node.append(avatar, body);
        const waiting = document.getElementById('chatWaiting');
        if (waiting) messages.insertBefore(node, waiting); else messages.append(node);
        messages.scrollTop = messages.scrollHeight;
        return body;
    }
    function clearChoices() { if (choicePanel) choicePanel.remove(); choicePanel = null; }
    function choices(body) { clearChoices(); choicePanel = document.createElement('div'); choicePanel.className = 'chat-tool-grid company-equipment-choices'; body.append(choicePanel); return choicePanel; }
    function button(parent, label, action) {
        const element = document.createElement('button'); element.type = 'button'; element.textContent = label;
        element.addEventListener('click', () => { if (!busy) action(); }); parent.append(element); return element;
    }
    function link(parent, label, path) {
        const url = new URL(path, location.href); if (url.origin !== location.origin) return;
        const a = document.createElement('a'); a.textContent = label; a.href = url.href; a.target = '_top'; parent.append(a);
    }
    function lockShortcuts() {
        disabledShortcuts = [...document.querySelectorAll('[data-prompt]')].map(node => [node, node.disabled]);
        disabledShortcuts.forEach(([node]) => { node.disabled = true; });
    }
    function release() {
        disabledShortcuts.forEach(([node, disabled]) => { node.disabled = disabled; }); disabledShortcuts = [];
        clearChoices(); step = ''; draft = {}; previewToken = null; uncertain = false;
    }
    async function request(path, payload) {
        const abort = new AbortController(); const timeout = setTimeout(() => abort.abort(), 30000);
        try {
            const response = await fetch(path, { method: payload ? 'POST' : 'GET', credentials: 'same-origin', cache: 'no-store', signal: abort.signal,
                ...(payload ? { headers: { 'Content-Type': 'application/json', 'RequestVerificationToken': form.querySelector('[name="__RequestVerificationToken"]').value }, body: JSON.stringify(payload) } : {}) });
            if (response.redirected || !(response.headers.get('content-type') || '').includes('application/json'))
                throw new Error(t('Access could not be confirmed. Open the company workspace to check your session and subscription.', 'تعذر تأكيد الوصول. افتح مساحة الشركة للتحقق من الجلسة والاشتراك.'));
            const result = await response.json();
            if (!response.ok) {
                const error = new Error(result.error || (result.errors ? Object.values(result.errors).flat().join('\n') : t('The device could not be saved.', 'تعذر حفظ الجهاز.')));
                error.code = result.code; throw error;
            }
            return result;
        } finally { clearTimeout(timeout); }
    }
    async function loading(action) {
        if (busy) return;
        busy = true; form.setAttribute('aria-busy', 'true');
        const controls = [form.querySelector('button[type="submit"]'), form.querySelector('.ai-voice-button'), startButton, ...document.querySelectorAll('.clear-chat')].filter(Boolean);
        const states = controls.map(node => [node, node.disabled]); controls.forEach(node => { node.disabled = true; });
        input.readOnly = true;
        try { await action(); }
        catch (error) { bubble(error.name === 'AbortError' ? t('The request took too long. Check the outcome before trying again.', 'استغرق الطلب وقتًا طويلًا. تحقق من النتيجة قبل إعادة المحاولة.') : error.message || t('Connection failed.', 'تعذر الاتصال.')); }
        finally { busy = false; input.readOnly = false; form.removeAttribute('aria-busy'); states.forEach(([node, disabled]) => { node.disabled = disabled; }); messages.scrollTop = messages.scrollHeight; }
    }
    function choose(field, list, prompt, next) {
        step = field;
        const panel = choices(bubble(prompt));
        const select = document.createElement('select'); select.setAttribute('aria-label', prompt);
        const placeholder = document.createElement('option'); placeholder.value = ''; placeholder.textContent = t('Choose…', 'اختاري…'); select.append(placeholder);
        list.forEach(item => { const option = document.createElement('option'); option.value = String(item.id); option.textContent = item.name; select.append(option); });
        panel.append(select);
        button(panel, t('Choose', 'اختيار'), () => {
            const item = list.find(x => String(x.id) === select.value); if (!item) return;
            draft[field] = item.id; bubble(item.name, true); next();
        });
        button(panel, t('Cancel', 'إلغاء'), cancel);
    }
    function branch() { choose('companyLocationId', catalog.branches, t('Choose the branch that owns the device.', 'اختاري الفرع التابع إله الجهاز.'), category); }
    function category() { choose('categoryId', catalog.categories, t('Choose its category.', 'اختاري تصنيف الجهاز.'), brand); }
    function brand() { choose('manufacturerId', catalog.brands, t('Choose its manufacturer.', 'اختاري الشركة المصنّعة.'), optional); }
    function optional() {
        step = 'optional';
        const panel = choices(bubble(t('The required details are ready. Add optional details, or review before saving?', 'البيانات الأساسية جاهزة. بدك تضيفي تفاصيل اختيارية أو تراجعي قبل الحفظ؟')));
        button(panel, t('Review now', 'مراجعة الآن'), preview);
        button(panel, t('Add optional details', 'إضافة تفاصيل اختيارية'), () => optionalField(0));
        button(panel, t('Cancel', 'إلغاء'), cancel);
    }
    function optionalField(index) {
        if (index >= fields.length) { preview(); return; }
        step = 'field:' + index;
        const panel = choices(bubble(fields[index][1]));
        button(panel, t('Skip', 'تخطي'), () => { draft[fields[index][0]] = null; optionalField(index + 1); });
        button(panel, t('Review now', 'مراجعة الآن'), preview); button(panel, t('Cancel', 'إلغاء'), cancel);
    }
    async function preview() {
        await loading(async () => {
            clearChoices(); previewToken = null;
            try {
                const result = await request('/company-equipment/chat/preview', draft); previewToken = result.token; step = 'confirm'; uncertain = false;
                const s = result.summary;
                const rows = [[t('Device', 'الجهاز'), s.name], [t('Branch', 'الفرع'), s.branch], [t('Category', 'التصنيف'), s.category], [t('Manufacturer', 'الشركة المصنّعة'), s.brand],
                    [t('Location', 'الموقع داخل الفرع'), s.internalLocation], [t('Model', 'الموديل'), s.modelNumber], [t('Serial', 'الرقم التسلسلي'), s.serialNumber],
                    [t('Purchase date', 'تاريخ الشراء'), s.purchaseDate?.slice(0, 10)], [t('Purchase price (JOD)', 'سعر الشراء بالدينار'), s.purchasePrice],
                    [t('Warranty end', 'انتهاء الضمان'), s.warrantyEndDate?.slice(0, 10)], [t('Notes', 'ملاحظات'), s.notes]];
                const text = rows.filter(([, value]) => value !== null && value !== undefined && value !== '').map(([label, value]) => label + ': ' + value).join('\n');
                confirmChoices(bubble(t('Review these details. Nothing is saved until you confirm.\n', 'راجعي البيانات. الجهاز ما بينحفظ إلا بعد تأكيدك.\n') + text));
            } catch (error) { step = 'retry-preview'; const panel = choices(bubble(error.message)); button(panel, t('Review again', 'إعادة المراجعة'), preview); button(panel, t('Start over', 'البدء من جديد'), restart); button(panel, t('Cancel', 'إلغاء'), cancel); }
        });
    }
    function confirmChoices(body) {
        const panel = choices(body);
        button(panel, uncertain ? t('Verify saved device', 'التحقق من حفظ الجهاز') : t('Confirm and save', 'تأكيد وحفظ'), save);
        if (!uncertain) { button(panel, t('Edit details', 'تعديل البيانات'), restart); button(panel, t('Cancel', 'إلغاء'), cancel); }
        link(panel, t('Company equipment', 'أجهزة الشركة'), '/company-equipment');
    }
    async function save() {
        if (step !== 'confirm' || !previewToken) return;
        await loading(async () => {
            try {
                uncertain = true;
                const result = await request('/company-equipment/chat/confirm', { token: previewToken, confirmed: true });
                release();
                const body = bubble(t('Device saved successfully: ', 'تم حفظ الجهاز بنجاح: ') + result.name);
                const panel = choices(body); link(panel, t('View device', 'عرض الجهاز'), result.url); link(panel, t('Add attachments or edit', 'إرفاق ملفات أو تعديل'), result.editUrl);
                button(panel, t('Add another device', 'إضافة جهاز آخر'), start);
                window.dispatchEvent(new Event('hm-company-equipment-added'));
            } catch (error) {
                if (['expired', 'invalid_draft', 'validation', 'already_processed'].includes(error.code)) {
                    uncertain = false; previewToken = null; step = 'retry-preview';
                    const panel = choices(bubble(error.message + '\n' + t('Check company equipment before starting a new addition.', 'راجعي أجهزة الشركة قبل بدء إضافة جديدة.')));
                    link(panel, t('Company equipment', 'أجهزة الشركة'), '/company-equipment'); button(panel, t('Start over', 'البدء من جديد'), restart); button(panel, t('Close', 'إغلاق'), () => release());
                } else {
                    confirmChoices(bubble(t('The result is not confirmed. Verify the same attempt; do not start a second addition.\n', 'نتيجة الحفظ غير مؤكدة. تحققي من نفس المحاولة قبل بدء إضافة ثانية.\n') + error.message));
                }
            }
        });
    }
    function cancel() {
        if (busy) return;
        if (uncertain) { confirmChoices(bubble(t('Verify the existing save attempt first.', 'تحققي من محاولة الحفظ الحالية أولًا.'))); return; }
        release(); bubble(t('Device addition cancelled.', 'تم إلغاء إضافة الجهاز.'));
    }
    function restart() { if (busy) return; release(); start(); }
    async function start() {
        if (busy || form.getAttribute('aria-busy') === 'true') return;
        if (step) { bubble(t('Finish this addition or cancel it first.', 'أكملي الإضافة الحالية أو ألغِيها أولًا.')); return; }
        release(); lockShortcuts(); step = 'loading';
        await loading(async () => {
            try {
                catalog = await request('/company-equipment/chat/options');
                if (!catalog.branches.length || !catalog.categories.length || !catalog.brands.length) {
                    release(); const body = bubble(t('A branch, category and manufacturer must be available before adding equipment.', 'لازم يتوفر فرع وتصنيف وشركة مصنّعة قبل إضافة الجهاز.'));
                    link(choices(body), t('Open equipment registration', 'فتح إضافة الأجهزة'), '/company-add-equipment'); return;
                }
                step = 'name'; bubble(t('What is the device name? You can cancel at any step.', 'شو اسم الجهاز؟ بتقدري تلغي بأي خطوة.'));
            } catch (error) { release(); throw error; }
        });
    }
    async function handle(text) {
        bubble(text, true);
        if (isCancel(text)) { cancel(); return; }
        if (step === 'name') {
            if (text.length > 150) { bubble(t('Use up to 150 characters.', 'الحد الأقصى 150 حرفًا.')); return; }
            draft.name = text; branch(); return;
        }
        const selections = { companyLocationId: [catalog.branches, category], categoryId: [catalog.categories, brand], manufacturerId: [catalog.brands, optional] };
        if (selections[step]) {
            const [list, next] = selections[step]; const item = matchOption(text, list);
            if (!item) { bubble(t('Choose from the list, or type its exact name or number.', 'اختاري من القائمة، أو اكتبي الاسم المطابق أو الرقم.')); return; }
            draft[step] = item.id; next(); return;
        }
        if (step === 'optional') { if (isSkip(text) || isConfirm(text) || /مراجعه|review/i.test(normalize(text))) await preview(); else optionalField(0); return; }
        if (step.startsWith('field:')) {
            const index = Number(step.split(':')[1]); const [field, , kind, limit] = fields[index];
            let value = isSkip(text) ? null : text;
            if (value !== null && kind === 'text' && value.length > limit) { bubble(t('That value is too long.', 'القيمة طويلة جدًا.')); return; }
            if (value !== null && kind === 'amount') { value = parseAmount(text); if (value === null) { bubble(t('Enter a valid non-negative JOD amount with at most two decimals.', 'أدخلي مبلغًا صحيحًا بالدينار، غير سالب وبحد أقصى منزلتين عشريتين.')); return; } }
            if (value !== null && /Date$/.test(kind)) {
                value = text.replace(/[٠-٩۰-۹]/g, c => String(c.charCodeAt(0) - (c <= '٩' ? 0x660 : 0x6f0)));
                if (!validDate(value) || kind === 'purchaseDate' && value > catalog.today || kind === 'warrantyDate' && draft.purchaseDate && value < draft.purchaseDate) {
                    bubble(t('Enter a valid YYYY-MM-DD date. Purchase cannot be in the future; warranty cannot end before purchase.', 'أدخلي تاريخًا صحيحًا بصيغة YYYY-MM-DD. الشراء لا يكون بالمستقبل والضمان لا ينتهي قبل الشراء.')); return;
                }
            }
            draft[field] = value; optionalField(index + 1); return;
        }
        if (step === 'confirm') { if (isConfirm(text)) await save(); else bubble(t('Confirm to save, or cancel. You may edit using the buttons.', 'اكتبي تأكيد للحفظ أو إلغاء، أو عدّلي من الأزرار.')); return; }
        bubble(t('Use the available buttons to continue.', 'استخدمي الأزرار الظاهرة للمتابعة.'));
    }
    startButton.addEventListener('click', start);
    // Capture only the company add-device flow. All other messages keep the existing handler.
    form.addEventListener('submit', event => {
        const text = input.value.trim();
        if (!step && !isAddIntent(text)) return;
        event.preventDefault(); event.stopImmediatePropagation();
        if (busy || form.getAttribute('aria-busy') === 'true' || !text) return;
        input.value = '';
        if (!step) { bubble(text, true); start(); }
        else handle(text).catch(() => bubble(t('Unable to continue. Retry the current step.', 'تعذرت المتابعة. أعيدي المحاولة من الخطوة الحالية.')));
    }, true);
})();
