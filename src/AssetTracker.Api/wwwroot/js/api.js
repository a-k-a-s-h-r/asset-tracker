const USER_STORAGE_KEY = "assetTracker.actingAs";

export class ApiError extends Error {
  constructor(status, message, fieldErrors = {}) {
    super(message);
    this.status = status;
    this.fieldErrors = fieldErrors;
  }
}

export function getActingAs() {
  return localStorage.getItem(USER_STORAGE_KEY) || "";
}

export function setActingAs(name) {
  localStorage.setItem(USER_STORAGE_KEY, name.trim());
}

export function getLookups(signal) {
  return request("/lookups", { signal });
}

export function getAssets(filters, signal) {
  const query = new URLSearchParams();

  for (const [key, value] of Object.entries(filters)) {
    if (value !== "" && value !== null && value !== undefined) {
      query.set(key, value);
    }
  }

  return request(`/assets?${query}`, { signal });
}

export function createAsset(asset) {
  return request("/assets", { method: "POST", body: asset });
}

export function updateAsset(id, asset) {
  return request(`/assets/${id}`, { method: "PUT", body: asset });
}

export function getAudit(id) {
  return request(`/assets/${id}/audit`);
}

async function request(path, { method = "GET", body, signal } = {}) {
  const headers = { Accept: "application/json" };

  const user = getActingAs().replace(/[^\x20-\x7E]/g, "");
  if (user) {
    headers["X-User"] = user;
  }

  if (body !== undefined) {
    headers["Content-Type"] = "application/json";
  }

  let response;
  try {
    response = await fetch(path, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
      signal,
    });
  } catch (error) {
    if (error.name === "AbortError") {
      throw error;
    }
    throw new ApiError(0, "Could not reach the server. Is the app running?");
  }

  if (response.ok) {
    return response.json();
  }

  throw await toApiError(response);
}

async function toApiError(response) {
  let problem = null;
  try {
    problem = await response.json();
  } catch {
    problem = null;
  }

  const fieldErrors = {};

  for (const [key, messages] of Object.entries(problem?.errors ?? {})) {
    const field = toFieldName(key);

    if (field === "request") {
      continue;
    }

    fieldErrors[field] = key.startsWith("$.") ? "Choose a valid value." : messages[0];
  }

  const message = problem?.title ?? `Request failed (${response.status}).`;
  return new ApiError(response.status, message, fieldErrors);
}

function toFieldName(key) {
  const name = key.replace(/^\$\./, "");
  return name.charAt(0).toLowerCase() + name.slice(1);
}
