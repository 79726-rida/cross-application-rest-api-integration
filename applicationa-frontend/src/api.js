const API_BASE_URL = import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5106";

async function handleResponse(response) {
  if (!response.ok) {
    const text = await response.text().catch(() => "");
    throw new Error(`Request failed (${response.status}): ${text || response.statusText}`);
  }
  if (response.status === 204) {
    return null;
  }
  return response.json();
}

// --- This application's own (local) products: full CRUD ---

export async function fetchLocalProducts() {
  const response = await fetch(`${API_BASE_URL}/api/products`);
  return handleResponse(response);
}

export async function createProduct(product) {
  const response = await fetch(`${API_BASE_URL}/api/products`, {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(product),
  });
  return handleResponse(response);
}

export async function updateProduct(id, product) {
  const response = await fetch(`${API_BASE_URL}/api/products/${id}`, {
    method: "PUT",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(product),
  });
  return handleResponse(response);
}

export async function deleteProduct(id) {
  const response = await fetch(`${API_BASE_URL}/api/products/${id}`, {
    method: "DELETE",
  });
  return handleResponse(response);
}

// --- External (partner) products: read-only, fetched through OUR OWN
// backend, which is the one actually calling the partner's API. ---

export async function fetchPartnerProducts() {
  const response = await fetch(`${API_BASE_URL}/api/partner-products`);
  return handleResponse(response);
}
