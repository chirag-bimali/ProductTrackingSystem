import { t } from "./labels.js";

const view = document.querySelector("#view");
const heading = document.querySelector("#heading");
const notice = document.querySelector("#notice");
const languageButton = document.querySelector("#language");
const signout = document.querySelector("#signout");
const state = { language: "en", token: null, roles: [], mode: "login", locations: [], queue: [],
    application: null, selection: null, edits: {}, urls: [], busy: false };
const tr = key => t(key, state.language);
const personalSlots = ["CitizenshipFront", "CitizenshipBack", "PersonalPhoto"];
const kindForRole = { Farmer: "Farm", Retailer: "Retail", Wholesaler: "Wholesale", FactoryAdmin: "Factory" };
const editable = status => status === "Draft" || status === "Rejected";

function element(tag, text, cls) {
    const el = document.createElement(tag);
    if (text != null) el.textContent = text;
    if (cls) el.className = cls;
    return el;
}
function message(text = "", error = false) {
    notice.textContent = text;
    notice.classList.toggle("error", error);
}
async function perform(action) {
    if (state.busy) return;
    state.busy = true;
    view.inert = true;
    document.body.setAttribute("aria-busy","true");
    message();
    try { await action(); }
    catch (error) { message(error.message, true); notice.focus(); }
    finally { state.busy = false; view.inert = false; document.body.removeAttribute("aria-busy"); }
}
function button(key, action, primary = false) {
    const el = element("button", tr(key), primary ? "primary" : null);
    el.type = "button";
    el.onclick = () => perform(action);
    return el;
}
function field(parent, key, control) {
    const label = element("label", tr(key));
    label.append(control);
    parent.append(label);
    return control;
}
function select(options, value, placeholder = true) {
    const el = element("select");
    if (placeholder) el.add(new Option(tr("choose"), ""));
    for (const [id, name] of options) el.add(new Option(name, String(id)));
    el.value = String(value ?? "");
    return el;
}
async function api(path, method = "GET", body = null, binary = false) {
    const headers = { "Accept-Language": state.language };
    if (state.token) headers.Authorization = "Bearer " + state.token;
    if (body && !(body instanceof FormData)) {
        headers["Content-Type"] = "application/json";
        body = JSON.stringify(body);
    }
    const response = await fetch("/api/" + path, { method, headers, body, cache: "no-store" });
    if (!response.ok) {
        const failure = (await response.json().catch(() => ({}))).error;
        const details = Object.values(failure?.details ?? {}).flat().join("\n");
        const error = new Error(details || failure?.message || response.statusText);
        error.status = response.status;
        throw error;
    }
    if (binary) return response.blob();
    return response.status === 204 ? null : (await response.json()).data;
}
async function loadOwner() {
    try { state.application = await api("kyc/me"); }
    catch (e) { if (e.status !== 404) throw e; state.application = null; }
    state.mode = "owner";
}
async function loadQueue() {
    state.queue = await api("kycreview/queue");
    state.mode = "queue";
}
async function loadReview(id) {
    state.selection = id;
    state.application = await api("kycreview/applicants/" + id);
    state.mode = "review";
}
function loginForm() {
    const form = element("form", null, "login");
    const card = element("section");
    const email = field(card, "email", element("input"));
    email.type = "email"; email.required = true; email.autocomplete = "username";
    const password = field(card, "password", element("input"));
    password.type = "password"; password.required = true; password.autocomplete = "current-password";
    const login = element("button", tr("login"), "primary"); login.type = "submit"; card.append(login);
    form.append(card);
    form.onsubmit = event => {
        event.preventDefault();
        perform(async () => {
            const result = await api("auth/login", "POST", {email: email.value, password: password.value});
            state.token = result.token;
            const payload = JSON.parse(atob(result.token.split(".")[1].replaceAll("-","+").replaceAll("_","/")));
            state.roles = [payload.role ?? []].flat();
            if (state.roles.includes("LocalAdmin") || state.roles.some(role => kindForRole[role])) {
                state.locations = await api("kyc/locations");
                if (state.roles.includes("LocalAdmin")) await loadQueue(); else await loadOwner();
            } else state.mode = "excluded";
            render();
        });
    };
    return form;
}
function sectionFields(card, model, section, writable, kind) {
    const isPersonal = section === "personal";
    const fields = isPersonal ? ["legalName","dateOfBirth","citizenshipNumber"] : ["name"];
    if (!isPersonal && kind !== "Farm") fields.push("panNumber","registrationNumber");
    if (!isPersonal && ["Farm","Factory"].includes(kind)) fields.push("classification");
    const edits = state.edits[section] ??= {};
    const value = key => Object.hasOwn(edits,key) ? edits[key] : model[key];
    const inputField = (key,label = key) => {
        const input = field(card,label,element("input"));
        input.type = key === "dateOfBirth" ? "date" : "text";
        input.value = value(key) ?? ""; input.disabled = !writable;
        input.oninput = () => { edits[key] = input.value; };
    };
    fields.forEach(key => inputField(key));
    const muniKey = isPersonal ? "residentialMunicipalityId" : "municipalityId";
    const wardKey = isPersonal ? "residentialWardId" : "wardId";
    const names = state.locations.map(m => [m.id,state.language === "ne" ? m.nameNp : m.nameEn]);
    const municipality = field(card,"municipality", select(names,value(muniKey)));
    const wards = () => (state.locations.find(m => m.id === Number(municipality.value))?.wards ?? []).map(w => [w.id,w.number]);
    const ward = field(card,"ward",select(wards(),value(wardKey)));
    municipality.disabled = ward.disabled = !writable;
    municipality.onchange = () => {
        edits[muniKey] = Number(municipality.value) || null; edits[wardKey] = null;
        ward.replaceChildren(...select(wards(),null).children);
    };
    ward.onchange = () => { edits[wardKey] = Number(ward.value) || null; };
    inputField(isPersonal ? "residentialAddressLine" : "addressLine", "addressLine");
}
async function preview(container, doc) {
    const raw = await api("kyc/documents/" + doc.documentId,"GET",null,true);
    const bytes = new Uint8Array(await raw.slice(0,5).arrayBuffer());
    const pdf = bytes[0] === 37;
    const url = URL.createObjectURL(new Blob([raw], {type: pdf ? "application/pdf" : bytes[0] === 137 ? "image/png" : "image/jpeg"}));
    state.urls.push(url);
    const el = element(pdf ? "iframe" : "img",null,"preview");
    el.title = el.alt = tr(doc.slot); el.src = url;
    container.replaceChildren(el,button("close",() => { container.replaceChildren(); URL.revokeObjectURL(url); }));
}
function evidence(card, slot, writable) {
    const land = slot === "land";
    const docs = state.application?.documents ?? [];
    const doc = docs.find(d => land ? ["LandOwnership","LandLease"].includes(d.slot) : d.slot === slot);
    const row = element("div",null,"doc");
    row.append(element("strong",tr(slot)));
    let choice;
    if (land) {
        if (doc) row.append(element("p",tr("saved") + ": " + tr(doc.slot)));
        choice = select(["LandOwnership","LandLease"].map(s => [s,tr(s)]),doc?.slot);
        choice.disabled = !writable;
        field(row,"land",choice);
    }
    const actions = element("div",null,"actions");
    const viewer = element("div");
    if (doc) actions.append(button("open",() => preview(viewer,doc)));
    else actions.append(element("span",tr("noFile")));
    if (writable) {
        const picker = element("input"); picker.type="file";
        picker.accept = personalSlots.includes(slot) ? ".jpg,.jpeg,.png" : ".jpg,.jpeg,.png,.pdf";
        field(row,doc ? "replace" : "add",picker);
        picker.onchange = () => perform(async () => {
            const selected = land ? choice.value : slot;
            if (!selected) { picker.value=""; throw new Error(tr("choose") + " " + tr("land")); }
            const form = new FormData(); form.append("slot",selected); form.append("file",picker.files[0]);
            const path = state.application?.caseId ? "cases/"+state.application.caseId : "drafts";
            await api("kyc/"+path+"/documents","POST",form);
            await loadOwner(); render(); message(tr("saved"));
        });
        if (doc) actions.append(button("remove",async () => {
            if (!state.application?.caseId) await saveChanges();
            await api("kyc/cases/"+state.application.caseId+"/documents/"+doc.documentId,"DELETE");
            await loadOwner(); render();
        }));
    }
    row.append(actions,viewer); card.append(row);
}
function sectionCard(section, model, status, kind, reviewing) {
    const card = element("section"); card.append(element("h2",tr(section)),element("p",tr(status),"status"));
    if (reviewing) {
        const sectionName = section === "personal" ? "Personal" : "Business";
        const previous = (state.application.history ?? []).filter(entry => entry.section === sectionName).at(-1);
        if (previous?.decision === "Rejected") card.append(element("p", tr("reason") + ": " + previous.reason));
    }
    const writable = !reviewing && editable(status);
    sectionFields(card,model,section,writable,kind);
    const slots = section === "personal" ? personalSlots : kind === "Farm" ? ["land"] : ["PanCertificate","RegistrationCertificate"];
    slots.forEach(slot => evidence(card,slot,writable));
    if (reviewing) {
        const app = state.application;
        const canApprove = section === "personal" ? app.canApprove : status === "PendingReview" && app.status === "Approved";
        const canReject = section === "personal" ? app.canReject : canApprove;
        const id = section === "personal" ? app.personalKycApplicationId : app.business.id;
        const actions = element("div",null,"actions");
        let reason;
        const decide = async action => {
            if (action === "reject" && !reason.value.trim()) throw new Error(tr("reasonNeeded"));
            await api("kycreview/"+section+"/"+id+"/"+action, "POST", {expectedVersion:app.version,reason:reason?.value});
            await loadReview(state.selection); render(); message(tr("updated"));
        };
        if (canReject) reason = field(card,"reason", element("textarea"));
        if (canApprove) actions.append(button("approve",() => decide("approve"),true));
        if (canReject) actions.append(button(status === "Approved" ? "rejectPrior" : "reject",() => decide("reject")));
        card.append(actions);
    }
    return card;
}
async function saveChanges() {
    const a = state.application;
    const body = {};
    // A full form can explicitly clear a previously saved value. Sparse API patches
    // continue to leave omitted fields unchanged.
    function values(keys, current, edits) {
        return Object.fromEntries(keys.map(key => {
            const value = Object.hasOwn(edits,key) ? edits[key] : current?.[key];
            return [key, value === "" ? null : value ?? null];
        }));
    }
    if (Object.keys(state.edits.personal ?? {}).length) {
        Object.assign(body, values(["legalName","dateOfBirth","citizenshipNumber","residentialMunicipalityId",
            "residentialWardId","residentialAddressLine"], a, state.edits.personal), {replacePersonal:true});
    }
    if (Object.keys(state.edits.business ?? {}).length) {
        body.business = {...values(["name","municipalityId","wardId","addressLine","panNumber","registrationNumber",
            "classification"],a?.business,state.edits.business), replaceFields:true};
    }
    if (!a?.caseId || Object.keys(body).length) {
        await api(a?.caseId ? "kyc/cases/"+a.caseId+"/draft" : "kyc/drafts",a?.caseId ? "PATCH" : "POST",body);
        state.edits={};
    }
    await loadOwner();
}
function applicationView(reviewing) {
    const app = state.application;
    const kind = app?.business?.kind ?? state.roles.map(role => kindForRole[role]).find(Boolean);
    const pStatus=app?.status ?? "Draft", bStatus=app?.business?.status ?? "Draft";
    if (reviewing) {
        view.append(button("back",async()=>{await loadQueue();render();}),button("reopen",async()=>{await loadReview(state.selection);render();}));
        if (app.business.transferredForReview) view.append(element("p",tr("transferred")));
    }
    const cards=element("div",null,"cards");
    cards.append(sectionCard("personal",app ?? {},pStatus,kind,reviewing),sectionCard("business",app?.business ?? {},bStatus,kind,reviewing));
    view.append(cards);
    if (reviewing) {
        const history=element("section"), list=element("ol",null,"history");
        history.append(element("h2",tr("history")),list);
        for (const h of app.history) {
            const place=state.locations.find(m=>m.id===h.municipalityId);
            const municipality=(state.language==="ne"?place?.nameNp:place?.nameEn) ?? h.municipalityId;
            const item=element("li",tr(h.section)+" · "+tr(h.decision)+" · "+municipality+" · "+new Date(h.reviewedAt).toLocaleString(state.language));
            item.append(element("div",tr("reviewer")+": "+h.reviewerId));
            if (h.reason) item.append(element("p",h.reason));
            list.append(item);
        }
        view.append(history); return;
    }
    if (app?.rejectionReason) view.prepend(element("p",tr("reason")+": "+app.rejectionReason));
    const actions=element("div",null,"actions");
    if (editable(pStatus) || editable(bStatus)) {
        actions.append(button("save",async()=>{await saveChanges();render();message(tr("saved"));}));
        actions.append(button(pStatus==="Rejected" || bStatus==="Rejected" ? "resubmit" : "submit",async()=>{
            await saveChanges(); render();
            await api("kyc/cases/"+state.application.caseId+"/submit","POST");
            await loadOwner(); render(); message(tr("updated"));
        },true));
        if (app?.caseId && bStatus==="Draft") actions.append(button("discard",async()=>{
            if (!confirm(tr("confirmDiscard"))) return;
            await api("kyc/cases/"+app.caseId+"/draft","DELETE");state.edits={};await loadOwner();render();
        }));
    } else actions.append(button("refresh",async()=>{await loadOwner();render();}));
    if (pStatus==="Approved" && bStatus==="Approved") {
        view.prepend(element("p",tr("complete"),"status"));
        actions.append(button("businessRecord",async()=>{const b=await api("kyc/business");message(b.name+" · "+tr(b.kind));},true));
    }
    view.append(actions);
}
function render() {
    state.urls.forEach(url=>URL.revokeObjectURL(url)); state.urls=[];
    document.documentElement.lang=state.language;
    languageButton.textContent=state.language==="en" ? "नेपाली":"English";
    signout.hidden=!state.token; signout.textContent=tr("logout");
    heading.textContent=tr(["review","queue"].includes(state.mode)?"review":"title");
    view.replaceChildren();
    if (state.mode==="login") view.append(loginForm());
    else if (state.mode==="excluded") view.append(element("p",tr("unavailable")));
    else if (state.mode==="queue") {
        const section=element("section");section.append(element("h2",tr("queue")),button("refresh",async()=>{await loadQueue();render();}));
        if (!state.queue.length) section.append(element("p",tr("empty")));
        for(const row of state.queue) {
            const b=button("open",async()=>{state.edits={};await loadReview(row.userId);render();});
            b.textContent=row.legalName+" · "+tr(row.applicationKind);
            const item=element("p"); item.append(b); section.append(item);
        }
        view.append(section);
    } else applicationView(state.mode==="review");
}
languageButton.onclick=()=>{if (!state.busy) {state.language=state.language==="en"?"ne":"en";message();render();}};
signout.onclick=()=>{if (!state.busy) {Object.assign(state,{token:null,roles:[],mode:"login",application:null,edits:{},queue:[],locations:[],selection:null});message();render();}};
render();
