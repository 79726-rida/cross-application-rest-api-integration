import { useEffect, useState } from "react";
import {
  fetchLocalProducts,
  fetchPartnerProducts,
  createProduct,
  updateProduct,
  deleteProduct,
} from "./api";
import "./App.css";

const emptyForm = { name: "", description: "", price: "", currency: "PLN" };

function ProductForm({ initialValue, onSubmit, onCancel, submitLabel }) {
  const [form, setForm] = useState(initialValue ?? emptyForm);

  useEffect(() => {
    setForm(initialValue ?? emptyForm);
  }, [initialValue]);

  function handleChange(event) {
    const { name, value } = event.target;
    setForm((prev) => ({ ...prev, [name]: value }));
  }

  function handleSubmit(event) {
    event.preventDefault();
    onSubmit({
      name: form.name,
      description: form.description,
      price: Number(form.price),
      currency: form.currency,
    });
  }

  return (
    <form className="product-form" onSubmit={handleSubmit}>
      <input
        name="name"
        placeholder="Name"
        value={form.name}
        onChange={handleChange}
        required
      />
      <input
        name="description"
        placeholder="Description"
        value={form.description ?? ""}
        onChange={handleChange}
      />
      <input
        name="price"
        type="number"
        step="0.01"
        min="0"
        placeholder="Price"
        value={form.price}
        onChange={handleChange}
        required
      />
      <input
        name="currency"
        placeholder="Currency"
        value={form.currency}
        onChange={handleChange}
        maxLength={10}
        required
      />
      <div className="form-actions">
        <button type="submit">{submitLabel}</button>
        {onCancel && (
          <button type="button" onClick={onCancel}>
            Cancel
          </button>
        )}
      </div>
    </form>
  );
}

function ProductTable({ products, badgeClass, badgeLabel, onEdit, onDelete }) {
  const [confirmingId, setConfirmingId] = useState(null);

  if (products.length === 0) {
    return <p className="empty">No products.</p>;
  }
  return (
    <table className="product-table">
      <thead>
        <tr>
          <th>Name</th>
          <th>Description</th>
          <th>Price</th>
          <th>Source</th>
          {(onEdit || onDelete) && <th>Actions</th>}
        </tr>
      </thead>
      <tbody>
        {products.map((p) => (
          <tr key={p.id}>
            <td>{p.name}</td>
            <td>{p.description}</td>
            <td>
              {p.price.toFixed(2)} {p.currency}
            </td>
            <td>
              <span className={`badge ${badgeClass}`}>{badgeLabel}</span>{" "}
              {p.source}
            </td>
            {(onEdit || onDelete) && (
              <td className="row-actions">
                {onEdit && <button onClick={() => onEdit(p)}>Edit</button>}
                {onDelete && confirmingId === p.id && (
                  <>
                    <button
                      className="danger"
                      onClick={() => {
                        setConfirmingId(null);
                        onDelete(p.id);
                      }}
                    >
                      Confirm delete
                    </button>
                    <button onClick={() => setConfirmingId(null)}>
                      Cancel
                    </button>
                  </>
                )}
                {onDelete && confirmingId !== p.id && (
                  <button
                    className="danger"
                    onClick={() => setConfirmingId(p.id)}
                  >
                    Delete
                  </button>
                )}
              </td>
            )}
          </tr>
        ))}
      </tbody>
    </table>
  );
}

export default function App() {
  const [localProducts, setLocalProducts] = useState([]);
  const [partnerResult, setPartnerResult] = useState({
    available: true,
    error: null,
    products: [],
  });
  const [editingProduct, setEditingProduct] = useState(null);
  const [showAddForm, setShowAddForm] = useState(false);
  const [statusMessage, setStatusMessage] = useState("");

  async function refresh() {
    try {
      const products = await fetchLocalProducts();
      setLocalProducts(products);
    } catch (err) {
      setStatusMessage(`Failed to load our products: ${err.message}`);
    }

    // The external call going through our OWN backend might fail on its
    // own (partner down) without that being an error for the rest of the
    // page - it already comes back as { available: false, ... }.
    try {
      const result = await fetchPartnerProducts();
      setPartnerResult(result);
    } catch (err) {
      setPartnerResult({ available: false, error: err.message, products: [] });
    }
  }

  useEffect(() => {
    refresh();
  }, []);

  async function handleCreate(product) {
    await createProduct(product);
    setShowAddForm(false);
    setStatusMessage("Product added.");
    refresh();
  }

  async function handleUpdate(product) {
    await updateProduct(editingProduct.id, product);
    setEditingProduct(null);
    setStatusMessage("Product updated.");
    refresh();
  }

  async function handleDelete(id) {
    await deleteProduct(id);
    setStatusMessage("Product deleted.");
    refresh();
  }

  return (
    <div className="app">
      <h1>{import.meta.env.VITE_APP_NAME ?? "Application A"} — Marketplace</h1>
      <p className="subtitle">
        Cross-Application REST API Integration demo. "Our products" live in
        this application's own database. "External supplier products" are
        fetched live, by this application's own backend, from the partner
        application's REST API.
      </p>

      {statusMessage && <p className="status">{statusMessage}</p>}

      <section>
        <div className="section-header">
          <h2>Our products</h2>
          <button onClick={() => setShowAddForm((v) => !v)}>
            {showAddForm ? "Close" : "Add product"}
          </button>
        </div>

        {showAddForm && (
          <ProductForm
            submitLabel="Create"
            onSubmit={handleCreate}
            onCancel={() => setShowAddForm(false)}
          />
        )}

        {editingProduct && (
          <ProductForm
            initialValue={editingProduct}
            submitLabel="Save"
            onSubmit={handleUpdate}
            onCancel={() => setEditingProduct(null)}
          />
        )}

        <ProductTable
          products={localProducts}
          badgeClass="local"
          badgeLabel="Local"
          onEdit={setEditingProduct}
          onDelete={handleDelete}
        />
      </section>

      <section>
        <h2>External supplier products</h2>
        {!partnerResult.available && (
          <p className="warning">
            The partner application's API is currently unavailable
            {partnerResult.error ? `: ${partnerResult.error}` : "."} Our own
            products above are unaffected.
          </p>
        )}
        <ProductTable
          products={partnerResult.products}
          badgeClass="external"
          badgeLabel="External"
        />
      </section>

      <button className="refresh" onClick={refresh}>
        Refresh
      </button>
    </div>
  );
}
