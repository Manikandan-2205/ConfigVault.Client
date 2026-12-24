// ConfigVault Admin UI — Responsive Sidebar, Drawers, Accessible Confirm Dialog, DataTables, Select2, and CSP-Safe Helpers
// Drawers close ONLY via Close (×) or Cancel button click (no backdrop click or Escape close).
(function () {
  "use strict";

  var lastTriggerEl = null;
  var pendingConfirmForm = null;

  function announce(message) {
    var live = document.getElementById("cvLiveRegion");
    if (live) {
      live.textContent = message;
    }
  }

  function resetDrawerForms(backdrop) {
    if (!backdrop) return;
    backdrop.querySelectorAll("form").forEach(function (form) {
      form.reset();
      if (window.jQuery) {
        window.jQuery(form).find("select.cv-select2").trigger("change");
      }
    });
  }

  function populateDrawer(backdrop, populateJson) {
    if (!backdrop || !populateJson) return;
    try {
      var data = JSON.parse(populateJson);
      Object.keys(data).forEach(function (key) {
        var val = data[key];
        if (Array.isArray(val)) {
          var set = val.map(String);
          backdrop.querySelectorAll('input[type="checkbox"][data-field="' + key + '"]').forEach(function (cb) {
            cb.checked = set.indexOf(cb.value) !== -1;
          });
          return;
        }
        var field = backdrop.querySelector('[data-field="' + key + '"]');
        if (!field) return;
        if (field.type === "checkbox") {
          field.checked = Boolean(val);
        } else if (field.tagName === "SELECT") {
          field.value = val == null ? "" : String(val);
          if (window.jQuery) window.jQuery(field).trigger("change");
        } else if (field.tagName === "INPUT" || field.tagName === "TEXTAREA") {
          field.value = val == null ? "" : String(val);
        } else {
          field.textContent = val == null ? "" : String(val);
        }
      });
    } catch (err) {
      console.error("Failed to populate drawer", err);
    }
  }

  function openDrawer(id, triggerEl) {
    var backdrop = document.getElementById(id);
    if (!backdrop) return;
    lastTriggerEl = triggerEl || document.activeElement;
    backdrop.hidden = false;
    var panel = backdrop.querySelector(".cv-drawer");
    if (panel) {
      panel.setAttribute("role", "dialog");
      panel.setAttribute("aria-modal", "true");
      panel.classList.add("translate-x-full");
      requestAnimationFrame(function () {
        panel.classList.remove("translate-x-full");
        var firstInput = panel.querySelector("input:not([type=hidden]):not([disabled]), select:not([disabled]), textarea:not([disabled]), .cv-drawer-close");
        if (firstInput) firstInput.focus();
      });
    }
  }

  function closeDrawer(backdrop) {
    if (!backdrop) return;
    var panel = backdrop.querySelector(".cv-drawer");
    if (panel) {
      panel.classList.add("translate-x-full");
      setTimeout(function () {
        backdrop.hidden = true;
        if (lastTriggerEl && typeof lastTriggerEl.focus === "function") {
          lastTriggerEl.focus();
          lastTriggerEl = null;
        }
      }, 180);
    } else {
      backdrop.hidden = true;
    }
  }

  function toggleMobileSidebar(open) {
    var sidebar = document.getElementById("appSidebar");
    var backdrop = document.getElementById("sidebarBackdrop");
    var toggleBtn = document.querySelector("[data-sidebar-toggle]");
    if (!sidebar || !backdrop) return;
    if (open) {
      sidebar.classList.add("is-open");
      backdrop.hidden = false;
      if (toggleBtn) toggleBtn.setAttribute("aria-expanded", "true");
      var closeBtn = sidebar.querySelector("[data-sidebar-close]");
      if (closeBtn) closeBtn.focus();
    } else {
      sidebar.classList.remove("is-open");
      backdrop.hidden = true;
      if (toggleBtn) {
        toggleBtn.setAttribute("aria-expanded", "false");
        toggleBtn.focus();
      }
    }
  }

  function openConfirmDialog(form, message, title, actionLabel) {
    var backdrop = document.getElementById("cvConfirmDialog");
    if (!backdrop) {
      return window.confirm(message);
    }
    pendingConfirmForm = form;
    lastTriggerEl = document.activeElement;
    var titleEl = document.getElementById("cvConfirmTitle");
    var msgEl = document.getElementById("cvConfirmMessage");
    var okBtn = document.getElementById("cvConfirmAccept");
    if (titleEl) titleEl.textContent = title || "Confirm Action";
    if (msgEl) msgEl.textContent = message;
    if (okBtn) okBtn.textContent = actionLabel || "Confirm";
    backdrop.hidden = false;
    var cancelBtn = document.getElementById("cvConfirmCancel");
    if (cancelBtn) cancelBtn.focus();
    return false;
  }

  function closeConfirmDialog() {
    var backdrop = document.getElementById("cvConfirmDialog");
    if (backdrop) backdrop.hidden = true;
    pendingConfirmForm = null;
    if (lastTriggerEl && typeof lastTriggerEl.focus === "function") {
      lastTriggerEl.focus();
      lastTriggerEl = null;
    }
  }

  function initSelect2(root) {
    if (!window.jQuery || !window.jQuery.fn || !window.jQuery.fn.select2) return;
    var $ = window.jQuery;
    $(root).find("select.cv-select2").each(function () {
      var $el = $(this);
      if ($el.hasClass("select2-hidden-accessible")) return;
      var $drawer = $el.closest(".cv-drawer");
      $el.select2({
        width: "100%",
        dropdownParent: $drawer.length ? $drawer : $(document.body),
        placeholder: $el.attr("data-placeholder") || "Select..."
      });
    });
  }

  function initDataTables() {
    if (!window.jQuery || !window.jQuery.fn || !window.jQuery.fn.DataTable) return;
    var $ = window.jQuery;
    $("table.cv-datatable").each(function () {
      var $table = $(this);
      if ($.fn.DataTable.isDataTable(this)) return;
      var orderCol = parseInt($table.attr("data-order-col") || "0", 10);
      var orderDir = $table.attr("data-order-dir") || "asc";
      var paging = $table.attr("data-paging") !== "false";
      var info = $table.attr("data-info") !== "false";
      $table.DataTable({
        paging: paging,
        info: info,
        pageLength: parseInt($table.attr("data-page-length") || "15", 10),
        lengthMenu: [10, 15, 25, 50, 100],
        order: [[orderCol, orderDir]],
        language: {
          search: "",
          searchPlaceholder: "Search table..."
        }
      });
    });
  }

  document.addEventListener("DOMContentLoaded", function () {
    initDataTables();
    initSelect2(document);
  });

  document.addEventListener("click", function (e) {
    // Mobile sidebar open/close
    if (e.target.closest("[data-sidebar-toggle]")) {
      e.preventDefault();
      toggleMobileSidebar(true);
      return;
    }
    if (e.target.closest("[data-sidebar-close]") || e.target.id === "sidebarBackdrop") {
      e.preventDefault();
      toggleMobileSidebar(false);
      return;
    }

    // Confirm modal buttons
    if (e.target.closest("#cvConfirmCancel") || e.target.id === "cvConfirmDialog") {
      e.preventDefault();
      closeConfirmDialog();
      return;
    }
    if (e.target.closest("#cvConfirmAccept")) {
      e.preventDefault();
      var formToSubmit = pendingConfirmForm;
      closeConfirmDialog();
      if (formToSubmit) {
        formToSubmit.dataset.confirmed = "true";
        if (typeof formToSubmit.requestSubmit === "function") {
          formToSubmit.requestSubmit();
        } else {
          formToSubmit.submit();
        }
      }
      return;
    }

    // Password visibility toggle
    var pwToggle = e.target.closest("[data-password-toggle]");
    if (pwToggle) {
      e.preventDefault();
      var inputId = pwToggle.getAttribute("data-password-toggle");
      var input = document.getElementById(inputId);
      if (input) {
        var reveal = input.type === "password";
        input.type = reveal ? "text" : "password";
        pwToggle.setAttribute("aria-pressed", reveal ? "true" : "false");
        pwToggle.setAttribute("aria-label", reveal ? "Hide password" : "Show password");
        var showIcon = pwToggle.querySelector("[data-eye-show]");
        var hideIcon = pwToggle.querySelector("[data-eye-hide]");
        if (showIcon && hideIcon) {
          showIcon.hidden = reveal;
          hideIcon.hidden = !reveal;
        }
      }
      return;
    }

    // Open right-side slide-over drawer
    var opener = e.target.closest("[data-modal-open]");
    if (opener) {
      e.preventDefault();
      var targetId = opener.getAttribute("data-modal-open");
      var backdrop = document.getElementById(targetId);
      resetDrawerForms(backdrop);
      var populate = opener.getAttribute("data-populate");
      if (populate) {
        populateDrawer(backdrop, populate);
      }
      openDrawer(targetId, opener);
      return;
    }

    // Close drawer ONLY on explicit Close (×) or Cancel button click
    var closer = e.target.closest("[data-modal-close]");
    if (closer) {
      e.preventDefault();
      closeDrawer(closer.closest(".cv-drawer-backdrop"));
      return;
    }

    // Dismiss alert banner
    var alertClose = e.target.closest("[data-alert-close]");
    if (alertClose) {
      var alertEl = alertClose.closest(".cv-alert");
      if (alertEl) alertEl.remove();
      return;
    }

    // Copy secret or key to clipboard
    var copier = e.target.closest("[data-copy-target], [data-copy-value]");
    if (copier) {
      var text = copier.getAttribute("data-copy-value");
      if (!text) {
        var src = document.getElementById(copier.getAttribute("data-copy-target"));
        text = src ? src.textContent.trim() : "";
      }
      if (text && navigator.clipboard) {
        navigator.clipboard.writeText(text).then(function () {
          var original = copier.textContent;
          copier.textContent = "Copied!";
          announce("Copied to clipboard.");
          setTimeout(function () { copier.textContent = original; }, 1600);
        });
      }
    }
  });

  // Escape closes mobile sidebar or custom confirmation dialog (never form drawers)
  document.addEventListener("keydown", function (e) {
    if (e.key !== "Escape") return;
    var confirmBackdrop = document.getElementById("cvConfirmDialog");
    if (confirmBackdrop && !confirmBackdrop.hidden) {
      closeConfirmDialog();
      return;
    }
    var sidebar = document.getElementById("appSidebar");
    if (sidebar && sidebar.classList.contains("is-open")) {
      toggleMobileSidebar(false);
    }
  });

  // Confirmation prompt on destructive form submits
  document.addEventListener("submit", function (e) {
    var form = e.target;
    var msg = form.getAttribute("data-confirm");
    if (!msg) return;
    if (form.dataset.confirmed === "true") {
      delete form.dataset.confirmed;
      return;
    }
    e.preventDefault();
    openConfirmDialog(
      form,
      msg,
      form.getAttribute("data-confirm-title") || "Confirm Action",
      form.getAttribute("data-confirm-action") || "Confirm"
    );
  });
})();
