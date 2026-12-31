(function () {
    function formatBytes(bytes) {
        if (!bytes || bytes <= 0) return "0 B";
        const units = ["B", "KB", "MB", "GB"];
        let size = bytes;
        let idx = 0;
        while (size >= 1024 && idx < units.length - 1) {
            size /= 1024;
            idx++;
        }
        return `${size.toFixed(size >= 10 ? 1 : 2)} ${units[idx]}`;
    }

    function formatDate(isoStr) {
        if (!isoStr) return "";
        const d = new Date(isoStr);
        if (Number.isNaN(d.getTime())) return "";
        const pad = (n) => String(n).padStart(2, "0");
        return `${pad(d.getDate())}/${pad(d.getMonth() + 1)}/${d.getFullYear()} ${pad(d.getHours())}:${pad(d.getMinutes())}`;
    }

    window.initDataManagementBrowser = function (options) {
        const browseUrl = options.browseUrl;
        const mode = options.mode === "file" ? "file" : "folder";
        const inputEl = document.getElementById(options.inputId);
        const browseBtn = document.getElementById(options.browseBtnId);
        const modal = document.getElementById("dmBrowserModal");
        const titleEl = document.getElementById("dmBrowserTitle");
        const closeBtn = document.getElementById("dmBrowserCloseBtn");
        const cancelBtn = document.getElementById("dmBrowserCancelBtn");
        const confirmBtn = document.getElementById("dmBrowserConfirmBtn");
        const upBtn = document.getElementById("dmBrowserUpBtn");
        const defaultBtn = document.getElementById("dmBrowserDefaultBtn");
        const drivesContainer = document.getElementById("dmBrowserDrives");
        const currentPathEl = document.getElementById("dmBrowserCurrentPath");
        const warningEl = document.getElementById("dmBrowserWarning");
        const listEl = document.getElementById("dmBrowserList");
        const selectedLabelEl = document.getElementById("dmBrowserSelectedLabel");

        if (!inputEl || !browseBtn || !modal) return;

        let currentPath = "";
        let parentPath = null;
        let defaultBackupPath = options.defaultPath || "";
        let selectedFilePath = "";

        titleEl.textContent = mode === "file"
            ? "Chọn file phục hồi (.bak / .pcf)"
            : "Chọn thư mục lưu trữ file sao lưu";
        confirmBtn.textContent = mode === "file" ? "Chọn file" : "Chọn thư mục này";

        function updateSelectionUi() {
            if (mode === "file") {
                confirmBtn.disabled = !selectedFilePath;
                selectedLabelEl.textContent = selectedFilePath
                    ? `Đã chọn: ${selectedFilePath}`
                    : "Nhấp chọn 1 file .bak hoặc .pcf để phục hồi";
            } else {
                confirmBtn.disabled = !currentPath;
                selectedLabelEl.textContent = currentPath
                    ? `Thư mục sẽ chọn: ${currentPath}`
                    : "";
            }
        }

        function closeModal() {
            modal.classList.remove("is-open");
        }

        async function loadPath(targetPath) {
            listEl.innerHTML = '<div class="dm-modal-empty">Đang tải danh sách...</div>';
            warningEl.style.display = "none";
            selectedFilePath = "";
            updateSelectionUi();

            const url = `${browseUrl}?mode=${encodeURIComponent(mode)}&path=${encodeURIComponent(targetPath || "")}`;
            try {
                const resp = await fetch(url, { headers: { "X-Requested-With": "XMLHttpRequest" } });
                const data = await resp.json();
                if (!resp.ok) {
                    warningEl.textContent = data.message || "Không thể duyệt thư mục.";
                    warningEl.style.display = "block";
                    listEl.innerHTML = "";
                    return;
                }

                currentPath = data.currentPath || "";
                parentPath = data.parentPath || null;
                if (data.defaultBackupPath) {
                    defaultBackupPath = data.defaultBackupPath;
                }

                currentPathEl.textContent = currentPath;
                currentPathEl.title = currentPath;
                upBtn.disabled = !parentPath;

                if (data.warningMessage) {
                    warningEl.textContent = data.warningMessage;
                    warningEl.style.display = "block";
                }

                // Danh sách ổ đĩa
                drivesContainer.innerHTML = "";
                (data.drives || []).forEach(function (drive) {
                    const btn = document.createElement("button");
                    btn.type = "button";
                    btn.className = "dm-small-btn";
                    btn.textContent = drive;
                    btn.addEventListener("click", function () {
                        loadPath(drive);
                    });
                    drivesContainer.appendChild(btn);
                });

                listEl.innerHTML = "";
                const dirs = data.directories || [];
                const files = data.files || [];

                if (dirs.length === 0 && files.length === 0) {
                    listEl.innerHTML = mode === "file"
                        ? '<div class="dm-modal-empty">Thư mục này không có thư mục con hay file .bak / .pcf nào.</div>'
                        : '<div class="dm-modal-empty">Thư mục này không có thư mục con. Bạn có thể bấm "Chọn thư mục này".</div>';
                }

                dirs.forEach(function (dir) {
                    const row = document.createElement("div");
                    row.className = "dm-entry-row";
                    row.innerHTML = `
                        <div class="dm-entry-main">
                            <span>&#128193;</span>
                            <span class="dm-entry-name"></span>
                        </div>
                        <span class="dm-entry-meta">Thư mục</span>
                    `;
                    row.querySelector(".dm-entry-name").textContent = dir.name;
                    row.addEventListener("click", function () {
                        loadPath(dir.fullPath);
                    });
                    listEl.appendChild(row);
                });

                if (mode === "file") {
                    files.forEach(function (file) {
                        const row = document.createElement("div");
                        row.className = "dm-entry-row";
                        row.innerHTML = `
                            <div class="dm-entry-main">
                                <span>&#128196;</span>
                                <span class="dm-entry-name"></span>
                            </div>
                            <span class="dm-entry-meta"></span>
                        `;
                        row.querySelector(".dm-entry-name").textContent = file.name;
                        row.querySelector(".dm-entry-meta").textContent =
                            `${formatBytes(file.fileSizeBytes)} · ${formatDate(file.lastModified)}`;

                        row.addEventListener("click", function () {
                            listEl.querySelectorAll(".dm-entry-row.is-selected").forEach(function (el) {
                                el.classList.remove("is-selected");
                            });
                            row.classList.add("is-selected");
                            selectedFilePath = file.fullPath;
                            updateSelectionUi();
                        });

                        row.addEventListener("dblclick", function () {
                            inputEl.value = file.fullPath;
                            closeModal();
                        });

                        listEl.appendChild(row);
                    });
                }

                updateSelectionUi();
            } catch (err) {
                warningEl.textContent = "Đã xảy ra lỗi khi kết nối máy chủ để duyệt thư mục.";
                warningEl.style.display = "block";
                listEl.innerHTML = "";
            }
        }

        browseBtn.addEventListener("click", function () {
            modal.classList.add("is-open");
            const startPath = (inputEl.value || "").trim() || defaultBackupPath;
            loadPath(startPath);
        });

        upBtn.addEventListener("click", function () {
            if (parentPath) loadPath(parentPath);
        });

        defaultBtn.addEventListener("click", function () {
            loadPath(defaultBackupPath);
        });

        confirmBtn.addEventListener("click", function () {
            if (mode === "file" && selectedFilePath) {
                inputEl.value = selectedFilePath;
                closeModal();
            } else if (mode === "folder" && currentPath) {
                inputEl.value = currentPath;
                closeModal();
            }
        });

        closeBtn.addEventListener("click", closeModal);
        cancelBtn.addEventListener("click", closeModal);
        modal.addEventListener("click", function (e) {
            if (e.target === modal) closeModal();
        });
    };
})();
