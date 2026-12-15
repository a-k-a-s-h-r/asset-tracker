import {
  ApiError,
  createAsset,
  getActingAs,
  getAssets,
  getAudit,
  getLookups,
  setActingAs,
  updateAsset,
} from "./api.js";

const SEARCH_DELAY_MS = 300;
const FILTER_KEYS = ["category", "location", "status", "search"];
const FORM_FIELDS = ["assetCode", "name", "category", "location", "status"];
const ASSET_CODE_PATTERN = /^AST-\d{4}$/;
const FIELD_LABELS = {
  assetCode: "Asset code",
  name: "Name",
  category: "Category",
  location: "Location",
  status: "Status",
};

const state = { category: "", location: "", status: "", search: "", page: 1, pageSize: 10 };
let totalPages = 1;
let currentRequest = null;
let currentAssets = [];
let editingAsset = null;
let historyToken = 0;

const actingAsInput = document.getElementById("actingAs");
const addButton = document.getElementById("addButton");
const searchInput = document.getElementById("searchInput");
const categoryFilter = document.getElementById("categoryFilter");
const locationFilter = document.getElementById("locationFilter");
const statusFilter = document.getElementById("statusFilter");
const assetRows = document.getElementById("assetRows");
const message = document.getElementById("message");
const pageInfo = document.getElementById("pageInfo");
const prevButton = document.getElementById("prevButton");
const nextButton = document.getElementById("nextButton");
const assetDialog = document.getElementById("assetDialog");
const assetDialogTitle = document.getElementById("assetDialogTitle");
const assetForm = document.getElementById("assetForm");
const formError = document.getElementById("formError");
const saveButton = document.getElementById("saveButton");
const cancelButton = document.getElementById("cancelButton");
const historyDialog = document.getElementById("historyDialog");
const historyTitle = document.getElementById("historyTitle");
const historyList = document.getElementById("historyList");
const historyCloseButton = document.getElementById("historyCloseButton");

await init();

async function init() {
  actingAsInput.value = getActingAs();
  readStateFromUrl();

  try {
    const lookups = await getLookups();
    fillSelect(categoryFilter, lookups.categories);
    fillSelect(locationFilter, lookups.locations);
    fillSelect(statusFilter, lookups.statuses);
    fillSelect(field("category"), lookups.categories, "Select a category");
    fillSelect(field("location"), lookups.locations, "Select a location");
    fillSelect(field("status"), lookups.statuses, "Select a status");
  } catch (error) {
    showMessage(error.message, true);
    return;
  }

  syncControlsFromState();
  wireEvents();
  await loadAssets();
}

function wireEvents() {
  actingAsInput.addEventListener("input", () => setActingAs(actingAsInput.value));

  categoryFilter.addEventListener("change", () => applyFilter("category", categoryFilter.value));
  locationFilter.addEventListener("change", () => applyFilter("location", locationFilter.value));
  statusFilter.addEventListener("change", () => applyFilter("status", statusFilter.value));

  const applySearch = debounce(() => applyFilter("search", searchInput.value.trim()), SEARCH_DELAY_MS);
  searchInput.addEventListener("input", applySearch);

  prevButton.addEventListener("click", () => goToPage(state.page - 1));
  nextButton.addEventListener("click", () => goToPage(state.page + 1));

  addButton.addEventListener("click", openAddDialog);
  assetRows.addEventListener("click", onRowAction);
  cancelButton.addEventListener("click", () => assetDialog.close());
  historyCloseButton.addEventListener("click", () => historyDialog.close());
  assetForm.addEventListener("submit", onSubmit);
  assetForm.addEventListener("input", (event) => clearFieldError(event.target.name));
}

function applyFilter(key, value) {
  state[key] = value;
  state.page = 1;
  saveStateToUrl();
  loadAssets();
}

function goToPage(page) {
  if (page < 1 || page > totalPages) {
    return;
  }

  state.page = page;
  saveStateToUrl();
  loadAssets();
}

async function loadAssets() {
  currentRequest?.abort();
  const controller = new AbortController();
  currentRequest = controller;

  showMessage("Loading...");

  try {
    const result = await getAssets(state, controller.signal);

    if (result.totalCount > 0 && state.page > result.totalPages) {
      state.page = result.totalPages;
      saveStateToUrl();
      return loadAssets();
    }

    totalPages = Math.max(result.totalPages, 1);
    currentAssets = result.items;
    renderRows(result.items);
    updatePager(result);
    showMessage(result.totalCount === 0 ? "No assets match your filters." : "");
  } catch (error) {
    if (error.name === "AbortError") {
      return;
    }
    showMessage(error.message, true);
  }
}

function onRowAction(event) {
  const button = event.target.closest("button[data-action]");
  if (!button) {
    return;
  }

  const id = Number(button.closest("tr").dataset.id);
  const asset = currentAssets.find((item) => item.id === id);

  if (!asset) {
    return;
  }

  if (button.dataset.action === "edit") {
    openEditDialog(asset);
  } else if (button.dataset.action === "history") {
    openHistoryDialog(asset);
  }
}

async function openHistoryDialog(asset) {
  const token = ++historyToken;
  historyTitle.textContent = `History for ${asset.assetCode}`;
  historyList.textContent = "Loading...";
  historyDialog.showModal();

  try {
    const entries = await getAudit(asset.id);

    if (token === historyToken) {
      renderHistory(entries);
    }
  } catch (error) {
    if (token === historyToken) {
      historyList.textContent = error.status === 404
        ? "This asset no longer exists."
        : error.message;
    }
  }
}

function renderHistory(entries) {
  if (entries.length === 0) {
    historyList.textContent = "No history yet.";
    return;
  }

  historyList.replaceChildren(...entries.map(createHistoryEntry));
}

function createHistoryEntry(entry) {
  const container = document.createElement("div");
  container.className = "history-entry";

  const meta = document.createElement("div");
  meta.className = "history-meta";
  meta.textContent = `${entry.action} by ${entry.changedBy} on ${formatDate(entry.timestamp)}`;

  const list = document.createElement("ul");
  for (const [fieldName, change] of Object.entries(entry.changes)) {
    list.append(createChangeItem(fieldName, change));
  }

  container.append(meta, list);
  return container;
}

function createChangeItem(fieldName, change) {
  const item = document.createElement("li");
  item.append(`${FIELD_LABELS[fieldName] ?? fieldName}: `);

  if (change.old !== null) {
    const oldValue = document.createElement("span");
    oldValue.className = "old-value";
    oldValue.textContent = change.old;
    item.append(oldValue, " \u2192 ");
  }

  const newValue = document.createElement("span");
  newValue.className = "new-value";
  newValue.textContent = change.new;
  item.append(newValue);

  return item;
}

function openAddDialog() {
  editingAsset = null;
  assetDialogTitle.textContent = "Add asset";
  assetForm.reset();
  clearErrors();
  assetDialog.showModal();
  field("assetCode").focus();
}

function openEditDialog(asset) {
  editingAsset = asset;
  assetDialogTitle.textContent = `Edit ${asset.assetCode}`;
  assetForm.reset();
  clearErrors();

  for (const name of FORM_FIELDS) {
    field(name).value = asset[name];
  }

  assetDialog.showModal();
  field("assetCode").focus();
}

async function onSubmit(event) {
  event.preventDefault();
  clearErrors();

  const values = readForm();
  const errors = validate(values);

  if (Object.keys(errors).length > 0) {
    showFieldErrors(errors);
    return;
  }

  const wasEditing = editingAsset !== null;
  saveButton.disabled = true;

  try {
    const saved = wasEditing
      ? await updateAsset(editingAsset.id, values)
      : await createAsset(values);

    const unchanged = wasEditing && saved.updatedAt === editingAsset.updatedAt;
    assetDialog.close();
    await loadAssets();
    showMessage(describeSave(saved, wasEditing, unchanged));
  } catch (error) {
    if (!(error instanceof ApiError)) {
      throw error;
    }

    const shown = showFieldErrors(error.fieldErrors);
    if (!shown) {
      formError.textContent = error.status === 404
        ? "This asset no longer exists. Close this window and refresh the list."
        : error.message;
    }
  } finally {
    saveButton.disabled = false;
  }
}

function describeSave(saved, wasEditing, unchanged) {
  if (!wasEditing) {
    return `Asset ${saved.assetCode} created.`;
  }
  return unchanged ? "No changes to save." : `Asset ${saved.assetCode} updated.`;
}

function readForm() {
  const values = {};

  for (const name of FORM_FIELDS) {
    values[name] = field(name).value.trim();
  }

  values.assetCode = values.assetCode.toUpperCase();
  field("assetCode").value = values.assetCode;
  field("name").value = values.name;

  return values;
}

function validate(values) {
  const errors = {};

  if (!values.assetCode) {
    errors.assetCode = "Asset code is required.";
  } else if (!ASSET_CODE_PATTERN.test(values.assetCode)) {
    errors.assetCode = "Asset code must look like AST-1001.";
  }

  if (!values.name) {
    errors.name = "Name is required.";
  } else if (values.name.length < 2 || values.name.length > 100) {
    errors.name = "Name must be 2 to 100 characters.";
  }

  if (!values.category) {
    errors.category = "Category is required.";
  }

  if (!values.location) {
    errors.location = "Location is required.";
  }

  if (!values.status) {
    errors.status = "Status is required.";
  }

  return errors;
}

function showFieldErrors(errors) {
  const failing = FORM_FIELDS.filter((name) => errors[name]);

  for (const name of failing) {
    errorSpan(name).textContent = errors[name];
    field(name).classList.add("invalid");
  }

  if (failing.length > 0) {
    field(failing[0]).focus();
  }

  return failing.length > 0;
}

function clearErrors() {
  formError.textContent = "";

  for (const name of FORM_FIELDS) {
    clearFieldError(name);
  }
}

function clearFieldError(name) {
  if (!FORM_FIELDS.includes(name)) {
    return;
  }

  errorSpan(name).textContent = "";
  field(name).classList.remove("invalid");
}

function field(name) {
  return assetForm.elements[name];
}

function errorSpan(name) {
  return assetForm.querySelector(`[data-error-for="${name}"]`);
}

function renderRows(assets) {
  assetRows.replaceChildren(...assets.map(createRow));
}

function createRow(asset) {
  const row = document.createElement("tr");
  row.dataset.id = asset.id;

  row.append(
    createCell(asset.assetCode),
    createCell(asset.name),
    createCell(asset.category),
    createCell(asset.location),
    createStatusCell(asset.status),
    createCell(formatDate(asset.updatedAt)),
    createActionsCell()
  );

  return row;
}

function createCell(text) {
  const cell = document.createElement("td");
  cell.textContent = text;
  return cell;
}

function createStatusCell(status) {
  const cell = document.createElement("td");
  const badge = document.createElement("span");
  badge.className = `badge badge-${status}`;
  badge.textContent = status;
  cell.append(badge);
  return cell;
}

function createActionsCell() {
  const cell = document.createElement("td");
  cell.append(createActionButton("Edit", "edit"), createActionButton("History", "history"));
  return cell;
}

function createActionButton(label, action) {
  const button = document.createElement("button");
  button.type = "button";
  button.dataset.action = action;
  button.textContent = label;
  return button;
}

function updatePager(result) {
  pageInfo.textContent = `Page ${result.page} of ${totalPages} (${result.totalCount} assets)`;
  prevButton.disabled = result.page <= 1;
  nextButton.disabled = result.page >= totalPages;
}

function showMessage(text, isError = false) {
  message.textContent = text;
  message.classList.toggle("error", isError);
}

function formatDate(isoText) {
  return new Date(isoText).toLocaleString();
}

function fillSelect(select, values, placeholder = null) {
  if (placeholder) {
    const option = document.createElement("option");
    option.value = "";
    option.textContent = placeholder;
    select.append(option);
  }

  for (const value of values) {
    const option = document.createElement("option");
    option.value = value;
    option.textContent = value;
    select.append(option);
  }
}

function readStateFromUrl() {
  const params = new URLSearchParams(location.search);

  for (const key of FILTER_KEYS) {
    state[key] = params.get(key) ?? "";
  }

  state.page = Math.max(1, parseInt(params.get("page"), 10) || 1);
}

function syncControlsFromState() {
  categoryFilter.value = state.category;
  locationFilter.value = state.location;
  statusFilter.value = state.status;
  state.category = categoryFilter.value;
  state.location = locationFilter.value;
  state.status = statusFilter.value;
  searchInput.value = state.search;
}

function saveStateToUrl() {
  const params = new URLSearchParams();

  for (const key of FILTER_KEYS) {
    if (state[key]) {
      params.set(key, state[key]);
    }
  }

  if (state.page > 1) {
    params.set("page", state.page);
  }

  const query = params.toString();
  history.replaceState(null, "", query ? `?${query}` : location.pathname);
}

function debounce(callback, delay) {
  let timer;
  return (...args) => {
    clearTimeout(timer);
    timer = setTimeout(() => callback(...args), delay);
  };
}
