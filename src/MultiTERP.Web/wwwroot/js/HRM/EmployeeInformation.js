/* =========================================================
 * HRM Employee Information
 * Read-only smart-card employee profile with a searchable
 * selector, vertical section cards and a responsive dropdown.
 * ========================================================= */
(function ($) {
    "use strict";

    if (!$) {
        console.error("EmployeeInformation.js requires jQuery.");
        return;
    }

    $(function () {
        const page = document.getElementById("EmployeeInformationPage");
        if (!page) {
            return;
        }

        const config = page.dataset;
        const canOpenEntry = config.canOpenEntry === "true";
        const toast = App.toast;
        const ajax = App.ajax;
        const escapeHtml = App.escapeHtml;
        const makeUrl = App.makeUrl;

        const $picker = $("#employeeInfoPicker");
        const $loading = $("#employeeInfoLoading");
        const $empty = $("#employeeInfoEmpty");
        const $hero = $("#employeeInfoHero");
        const $workspace = $("#employeeInfoWorkspace");
        const $openEntry = $("#employeeInfoOpenEntry");

        let employees = [];
        let current = null;
        let activeTab = "personal";
        let requestSerial = 0;

        const tabs = {
            personal: "Personal",
            contact: "Contact",
            employment: "Employment",
            emergency: "Emergency",
            education: "Education",
            academic: "Academic",
            history: "Employment History",
            parents: "Parents",
            responsibilities: "Responsibilities",
            salary: "Salary",
            children: "Children",
            bank: "Bank & Statutory",
            files: "Files"
        };

        function esc(value) {
            return value === null || value === undefined || value === ""
                ? "-"
                : escapeHtml(String(value));
        }

        function dateValue(value) {
            return value ? escapeHtml(App.formatDate(App.isoDate(value))) : "-";
        }

        function boolBadge(value, yesLabel, noLabel) {
            return value
                ? App.toneBadge(yesLabel || "Yes", "success")
                : App.toneBadge(noLabel || "No", "muted");
        }

        function statusBadge(value) {
            const label = value || "-";
            const tone = label === "Active"
                ? "success"
                : (label === "Resigned" || label === "Terminated" ? "danger" : "warning");
            return App.toneBadge(label, tone);
        }

        function money(value, currency) {
            if (value === null || value === undefined || value === "") {
                return "-";
            }
            const code = String(currency || "USD").toUpperCase();
            return escapeHtml(App.money(value, code));
        }

        function field(label, value, options) {
            const opts = options || {};
            const content = opts.html ? value : esc(value);
            return '<div class="emp-info-field' + (opts.full ? " is-full" : "") + '">' +
                "<dt>" + escapeHtml(label) + "</dt>" +
                '<dd class="' + (opts.tone ? "is-" + opts.tone : "") + '">' + content + "</dd>" +
                "</div>";
        }

        function infoCard(title, icon, fieldsHtml, hint) {
            return '<section class="emp-info-card">' +
                '<header class="emp-info-card-head">' +
                    '<span class="emp-info-card-icon"><i class="fa-solid ' + icon + '" aria-hidden="true"></i></span>' +
                    '<div><h4>' + escapeHtml(title) + "</h4>" +
                    (hint ? '<p class="muted">' + escapeHtml(hint) + "</p>" : "") + "</div>" +
                "</header>" +
                '<dl class="emp-info-fields">' + fieldsHtml + "</dl>" +
                "</section>";
        }

        function cardCollection(title, icon, items, emptyText, buildFields) {
            const list = items || [];
            if (!list.length) {
                const emptyCard = '<section class="emp-info-card">' +
                    '<header class="emp-info-card-head">' +
                        '<span class="emp-info-card-icon"><i class="fa-solid ' + icon + '" aria-hidden="true"></i></span>' +
                        '<div><h4>' + escapeHtml(title) + "</h4></div>" +
                    "</header>" +
                    '<div class="emp-info-nothing"><i class="fa-solid fa-inbox" aria-hidden="true"></i><span>' +
                        escapeHtml(emptyText || "No records found.") + "</span></div>" +
                    "</section>";
                return '<div class="emp-info-grid">' + emptyCard + "</div>";
            }

            return '<div class="emp-info-grid">' + list.map(function (item, index) {
                const cardTitle = list.length > 1 ? title + " #" + (index + 1) : title;
                return infoCard(cardTitle, icon, buildFields(item, index));
            }).join("") + "</div>";
        }

        function safePhoto(path) {
            if (!path) {
                return null;
            }
            const value = String(path);
            return value.indexOf("/image/") === 0 ? value : null;
        }

        function renderAvatar(element, photoPath, name) {
            const $element = $(element);
            if (!$element.length) {
                return;
            }

            const photo = safePhoto(photoPath);
            if (photo) {
                $element.addClass("has-image").html(
                    $("<img>").addClass("emp-avatar-image").attr("src", photo).attr("alt", "")
                );
            } else {
                $element.removeClass("has-image").html(
                    $("<span>").addClass("emp-avatar-initials").text(App.initials(name || "Employee"))
                );
            }
        }

        function fullName(data) {
            return [data.firstName, data.middleName, data.lastName].filter(Boolean).join(" ").trim();
        }

        function renderHero(data) {
            const name = fullName(data) || data.employeeNo || "Employee";
            renderAvatar("#employeeInfoAvatar", data.photoPath, name);
            $("#employeeInfoEmployeeNo").text(data.employeeNo || "");
            $("#employeeInfoName").text(name);
            $("#employeeInfoStatus").html(statusBadge(data.employmentStatus));
            $("#employeeInfoActive").html(App.statusBadge(data.isActive));

            const roleParts = [data.designationName, data.departmentName].filter(Boolean);
            $("#employeeInfoRole").text(roleParts.length ? roleParts.join(" - ") : "Employee profile");

            const chips = [
                data.email ? { icon: "fa-envelope", text: data.email } : null,
                data.phoneNumber ? { icon: "fa-phone", text: data.phoneNumber } : null,
                data.employeeTypeName ? { icon: "fa-user-tag", text: data.employeeTypeName } : null,
                data.branchName ? { icon: "fa-building", text: data.branchName } : null
            ].filter(Boolean);

            $("#employeeInfoChips").html(chips.map(function (chip) {
                return '<span class="emp-info-chip"><i class="fa-solid ' + chip.icon + '" aria-hidden="true"></i>' +
                    escapeHtml(chip.text) + "</span>";
            }).join(""));

            const quick = [
                { label: "Department", value: data.departmentName, icon: "fa-sitemap" },
                { label: "Designation", value: data.designationName, icon: "fa-briefcase" },
                { label: "Branch", value: data.branchName, icon: "fa-building-columns" },
                { label: "Joined", value: data.joinedOn ? App.formatDate(App.isoDate(data.joinedOn)) : null, icon: "fa-calendar-check" }
            ];

            $("#employeeInfoQuick").html(quick.map(function (item) {
                return '<div class="emp-info-quick-item">' +
                    '<span class="emp-info-quick-icon"><i class="fa-solid ' + item.icon + '" aria-hidden="true"></i></span>' +
                    "<div><span>" + escapeHtml(item.label) + "</span><strong>" + esc(item.value) + "</strong></div>" +
                    "</div>";
            }).join(""));

            if (canOpenEntry) {
                $openEntry.prop("hidden", false).attr("href", config.entryUrl + "?id=" + encodeURIComponent(data.id));
            } else {
                $openEntry.prop("hidden", true);
            }
        }

        function renderPersonal(data) {
            return '<div class="emp-info-grid">' +
                infoCard("Identity", "fa-id-card-clip",
                    field("Employee number", data.employeeNo) +
                    field("First name", data.firstName) +
                    field("Middle name", data.middleName) +
                    field("Last name", data.lastName) +
                    field("Preferred name", data.preferredName) +
                    field("Date of birth", dateValue(data.dateOfBirth), { html: true }) +
                    field("Gender", data.gender) +
                    field("Marital status", data.maritalStatus) +
                    field("Blood group", data.bloodGroup) +
                    field("Nationality", data.nationality) +
                    field("Religion", data.religion)
                ) +
                infoCard("Identification", "fa-passport",
                    field("National ID", data.nationalId) +
                    field("Passport number", data.passportNumber) +
                    field("Passport expiry", dateValue(data.passportExpiryDate), { html: true }) +
                    field("Remarks", data.remarks, { full: true })
                ) +
                "</div>";
        }

        function renderContact(data) {
            return '<div class="emp-info-grid">' +
                infoCard("Contact details", "fa-address-book",
                    field("Work email", data.email) +
                    field("Personal email", data.personalEmail) +
                    field("Phone", data.phoneNumber) +
                    field("Alternate phone", data.alternatePhone) +
                    field("Work location", data.workLocation)
                ) +
                infoCard("Present address", "fa-location-dot",
                    field("Address", data.presentAddress, { full: true }) +
                    field("City", data.presentCity) +
                    field("State / province", data.presentState) +
                    field("Postal code", data.presentPostalCode) +
                    field("Country", data.presentCountry)
                ) +
                infoCard("Permanent address", "fa-house",
                    field("Address", data.permanentAddress, { full: true }) +
                    field("City", data.permanentCity) +
                    field("State / province", data.permanentState) +
                    field("Postal code", data.permanentPostalCode) +
                    field("Country", data.permanentCountry)
                ) +
                "</div>";
        }

        function renderEmployment(data) {
            return '<div class="emp-info-grid">' +
                infoCard("Placement", "fa-briefcase",
                    field("Department", data.departmentName) +
                    field("Section", data.sectionName) +
                    field("Designation", data.designationName) +
                    field("Job grade", data.jobGradeName) +
                    field("Employment type", data.employeeTypeName) +
                    field("Shift", data.shiftName) +
                    field("Branch", data.branchName) +
                    field("Reporting to", data.reportingToName)
                ) +
                infoCard("Employment status", "fa-user-check",
                    field("Employment status", statusBadge(data.employmentStatus), { html: true }) +
                    field("Active", App.statusBadge(data.isActive), { html: true }) +
                    field("Monthly salary", money(data.monthlySalary), { html: true }) +
                    field("Joined on", dateValue(data.joinedOn), { html: true }) +
                    field("Confirmation date", dateValue(data.confirmationDate), { html: true }) +
                    field("Probation end", dateValue(data.probationEndDate), { html: true }) +
                    field("Contract start", dateValue(data.contractStartDate), { html: true }) +
                    field("Contract end", dateValue(data.contractEndDate), { html: true }) +
                    field("Resignation date", dateValue(data.resignationDate), { html: true }) +
                    field("Termination date", dateValue(data.terminationDate), { html: true }) +
                    field("Termination reason", data.terminationReason, { full: true })
                ) +
                "</div>";
        }

        function renderEmergency(data) {
            return cardCollection("Emergency contact", "fa-kit-medical", data.emergencyContacts,
                "No emergency contacts recorded.",
                function (r) {
                    return field("Name", r.name) +
                        field("Relationship", r.relationship) +
                        field("Phone", r.phone) +
                        field("Alternate phone", r.alternatePhone) +
                        field("Email", r.email) +
                        field("Primary", boolBadge(r.isPrimary, "Primary", "No"), { html: true }) +
                        field("Remarks", r.remarks, { full: true });
                });
        }

        function renderEducation(data) {
            return cardCollection("Education qualification", "fa-graduation-cap", data.educations,
                "No education qualifications recorded.",
                function (r) {
                    return field("Qualification", r.qualification) +
                        field("Institution", r.institution) +
                        field("Field of study", r.fieldOfStudy) +
                        field("Grade", r.grade) +
                        field("Start date", dateValue(r.startDate), { html: true }) +
                        field("End date", dateValue(r.endDate), { html: true }) +
                        field("Completed", boolBadge(r.isCompleted, "Completed", "In progress"), { html: true }) +
                        field("Remarks", r.remarks, { full: true });
                });
        }

        function renderAcademic(data) {
            return cardCollection("Academic record", "fa-award", data.academicRecords,
                "No academic records recorded.",
                function (r) {
                    return field("Examination", r.examination) +
                        field("Board / university", r.boardOrUniversity) +
                        field("Institution", r.institution) +
                        field("Passing year", r.passingYear) +
                        field("Roll number", r.rollNumber) +
                        field("Grade / percentage", r.gradeOrPercentage) +
                        field("Subjects", r.subjects, { full: true }) +
                        field("Remarks", r.remarks, { full: true });
                });
        }

        function renderHistory(data) {
            return cardCollection("Previous employment", "fa-clock-rotate-left", data.employmentRecords,
                "No previous employment recorded.",
                function (r) {
                    return field("Company", r.companyName) +
                        field("Job title", r.jobTitle) +
                        field("Department", r.department) +
                        field("Employment type", r.employmentType) +
                        field("Location", r.location) +
                        field("Start date", dateValue(r.startDate), { html: true }) +
                        field("End date", dateValue(r.endDate), { html: true }) +
                        field("Last salary", money(r.lastSalary), { html: true }) +
                        field("Reporting to", r.reportingTo) +
                        field("Reason for leaving", r.reasonForLeaving) +
                        field("Current", boolBadge(r.isCurrent, "Current", "No"), { html: true }) +
                        field("Remarks", r.remarks, { full: true });
                });
        }

        function renderParents(data) {
            return cardCollection("Parent / guardian", "fa-people-roof", data.parents,
                "No parent or guardian details recorded.",
                function (r) {
                    return field("Relationship", r.relationship) +
                        field("Name", r.name) +
                        field("Occupation", r.occupation) +
                        field("Organization", r.organization) +
                        field("Phone", r.phone) +
                        field("Email", r.email) +
                        field("National ID", r.nationalId) +
                        field("Date of birth", dateValue(r.dateOfBirth), { html: true }) +
                        field("Address", r.address, { full: true }) +
                        field("Primary", boolBadge(r.isPrimary, "Primary", "No"), { html: true }) +
                        field("Remarks", r.remarks, { full: true });
                });
        }

        function renderResponsibilities(data) {
            return cardCollection("Job responsibility", "fa-list-check", data.jobResponsibilities,
                "No job responsibilities recorded.",
                function (r) {
                    return field("Title", r.title) +
                        field("Priority", r.priority) +
                        field("KPI / target", r.kpi) +
                        field("Start date", dateValue(r.startDate), { html: true }) +
                        field("End date", dateValue(r.endDate), { html: true }) +
                        field("Current", boolBadge(r.isCurrent, "Current", "No"), { html: true }) +
                        field("Description", r.description, { full: true }) +
                        field("Remarks", r.remarks, { full: true });
                });
        }

        function renderSalary(data) {
            return cardCollection("Salary revision", "fa-money-check-dollar", data.salaryDetails,
                "No salary details recorded.",
                function (r) {
                    return field("Effective date", dateValue(r.effectiveDate), { html: true }) +
                        field("Currency", r.currency) +
                        field("Basic salary", money(r.basicSalary, r.currency), { html: true }) +
                        field("House allowance", money(r.houseAllowance, r.currency), { html: true }) +
                        field("Medical allowance", money(r.medicalAllowance, r.currency), { html: true }) +
                        field("Transport allowance", money(r.transportAllowance, r.currency), { html: true }) +
                        field("Other allowance", money(r.otherAllowance, r.currency), { html: true }) +
                        field("Gross salary", money(r.grossSalary, r.currency), { html: true }) +
                        field("Tax amount", money(r.taxAmount, r.currency), { html: true }) +
                        field("Other deductions", money(r.otherDeductions, r.currency), { html: true }) +
                        field("Net salary", money(r.netSalary, r.currency), { html: true }) +
                        field("Pay frequency", r.payFrequency) +
                        field("Payment method", r.paymentMethod) +
                        field("Notes", r.notes, { full: true });
                });
        }

        function renderChildren(data) {
            return cardCollection("Child / dependant", "fa-children", data.children,
                "No children or dependants recorded.",
                function (r) {
                    return field("Name", r.name) +
                        field("Gender", r.gender) +
                        field("Date of birth", dateValue(r.dateOfBirth), { html: true }) +
                        field("School / occupation", r.schoolOrOccupation) +
                        field("National ID", r.nationalId) +
                        field("Dependant", boolBadge(r.isDependent, "Dependant", "No"), { html: true }) +
                        field("Remarks", r.remarks, { full: true });
                });
        }

        function renderBank(data) {
            return '<div class="emp-info-grid">' +
                infoCard("Bank details", "fa-building-columns",
                    field("Bank name", data.bankName) +
                    field("Account title", data.bankAccountTitle) +
                    field("Account number", data.bankAccountNumber) +
                    field("Branch", data.bankBranch) +
                    field("Routing number", data.bankRoutingNumber) +
                    field("SWIFT code", data.bankSwiftCode) +
                    field("IBAN", data.bankIban)
                ) +
                infoCard("Statutory and insurance", "fa-shield-halved",
                    field("Tax identifier", data.taxIdentifier) +
                    field("Social security number", data.socialSecurityNumber) +
                    field("Provident fund number", data.providentFundNumber) +
                    field("Pension number", data.pensionNumber) +
                    field("Health insurance provider", data.healthInsuranceProvider) +
                    field("Policy number", data.healthInsurancePolicyNumber) +
                    field("Insurance expiry", dateValue(data.healthInsuranceExpiryDate), { html: true })
                ) +
                "</div>";
        }

        function formatBytes(bytes) {
            const size = Number(bytes) || 0;
            if (size < 1024) {
                return size + " B";
            }
            if (size < 1024 * 1024) {
                return (size / 1024).toFixed(1) + " KB";
            }
            return (size / (1024 * 1024)).toFixed(1) + " MB";
        }

        function renderFiles(data) {
            const files = data.files || [];
            let body;
            if (!files.length) {
                body = '<div class="emp-info-nothing"><i class="fa-solid fa-folder-open" aria-hidden="true"></i>' +
                    "<span>No documents uploaded.</span></div>";
            } else {
                body = '<div class="emp-info-file-list">' + files.map(function (file) {
                    const url = makeUrl(config.downloadUrl, file.id);
                    return '<div class="emp-info-file-item">' +
                        '<span class="emp-info-file-icon"><i class="fa-solid fa-file-lines" aria-hidden="true"></i></span>' +
                        '<div class="emp-info-file-meta">' +
                            "<strong>" + esc(file.title || file.fileName) + "</strong>" +
                            '<span class="muted">' + esc(file.fileName) +
                                " &bull; " + esc(file.documentType || "Document") +
                                " &bull; " + escapeHtml(formatBytes(file.fileSize)) +
                                " &bull; " + dateValue(file.uploadedOn) + "</span>" +
                            (file.remarks ? '<span class="muted">' + escapeHtml(file.remarks) + "</span>" : "") +
                        "</div>" +
                        '<a class="btn btn-outline btn-sm" href="' + escapeHtml(url) + '" target="_blank" rel="noopener">' +
                            '<i class="fa-solid fa-download" aria-hidden="true"></i><span>Download</span>' +
                        "</a>" +
                    "</div>";
                }).join("") + "</div>";
            }

            return '<section class="emp-info-block">' +
                '<header class="emp-info-block-head">' +
                    '<div class="emp-info-block-title">' +
                        '<span class="emp-info-card-icon"><i class="fa-solid fa-folder-open" aria-hidden="true"></i></span>' +
                        "<h4>Employee documents</h4>" +
                    "</div>" +
                    '<span class="emp-info-count">' + files.length + "</span>" +
                "</header>" +
                body +
                "</section>";
        }

        const renderers = {
            personal: renderPersonal,
            contact: renderContact,
            employment: renderEmployment,
            emergency: renderEmergency,
            education: renderEducation,
            academic: renderAcademic,
            history: renderHistory,
            parents: renderParents,
            responsibilities: renderResponsibilities,
            salary: renderSalary,
            children: renderChildren,
            bank: renderBank,
            files: renderFiles
        };

        function renderActivePanel() {
            if (!current) {
                return;
            }

            const renderer = renderers[activeTab] || renderers.personal;
            $("#employeeInfoPanel").html(renderer(current));
            $("#employeeInfoSectionTitle").text(tabs[activeTab] || "Personal");
        }

        function switchTab(key) {
            if (!tabs[key]) {
                return;
            }

            activeTab = key;
            $workspace.find(".emp-tab-card[data-emp-tab]").each(function () {
                const active = this.dataset.empTab === key;
                $(this).toggleClass("is-active", active).attr("aria-selected", active ? "true" : "false");
            });
            $("#employeeInfoTabSelect").val(key);
            if (typeof window.refreshSelect2 === "function") {
                window.refreshSelect2($("#employeeInfoTabSelect"));
            }
            renderActivePanel();
        }

        function updateCounts(data) {
            $workspace.find("[data-emp-info-count]").each(function () {
                const key = this.dataset.empInfoCount;
                const list = data[key];
                $(this).text(Array.isArray(list) ? list.length : 0);
            });
        }

        function showState(state) {
            $loading.prop("hidden", state !== "loading");
            $empty.prop("hidden", state !== "empty");
            $hero.prop("hidden", state !== "ready");
            $workspace.prop("hidden", state !== "ready");
        }

        function applyEmployee(data) {
            current = data;
            renderHero(data);
            updateCounts(data);
            showState("ready");
            switchTab(activeTab);
        }

        function loadEmployee(id) {
            if (!id) {
                current = null;
                showState("empty");
                return;
            }

            const serial = ++requestSerial;
            showState("loading");

            ajax({ url: makeUrl(config.getUrl, id), method: "GET" })
                .done(function (response) {
                    if (serial !== requestSerial) {
                        return;
                    }
                    if (!response || !response.data) {
                        toast("error", "Unable to load the employee.");
                        showState("empty");
                        return;
                    }
                    applyEmployee(response.data);
                })
                .fail(function (xhr) {
                    if (serial !== requestSerial) {
                        return;
                    }
                    if (xhr.status === 404) {
                        toast("error", "That employee no longer exists.");
                    } else if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to view employees.");
                    } else {
                        toast("error", "Unable to load the employee.");
                    }
                    current = null;
                    $("#employeeInfoEmptyText").text("Select another employee to view their complete profile.");
                    showState("empty");
                });
        }

        function fillPicker(list, selectedId) {
            const currentValue = selectedId || $picker.val() || "";
            let html = '<option value="">Select an employee...</option>';
            list.forEach(function (employee) {
                const label = (employee.employeeNo ? employee.employeeNo + " - " : "") +
                    (employee.fullName || "Employee") +
                    (employee.designationName ? " (" + employee.designationName + ")" : "");
                html += '<option value="' + escapeHtml(employee.id) + '">' + escapeHtml(label) + "</option>";
            });
            $picker.html(html);

            if (typeof window.refreshSelect2 === "function") {
                window.refreshSelect2($picker);
            }

            const hasCurrent = list.some(function (employee) {
                return employee.id === currentValue;
            });
            const nextId = hasCurrent
                ? currentValue
                : (selectedId && list.some(function (e) { return e.id === selectedId; })
                    ? selectedId
                    : (list.length ? list[0].id : ""));

            $picker.val(nextId);
            if (typeof window.refreshSelect2 === "function") {
                window.refreshSelect2($picker);
            }

            if (!list.length) {
                current = null;
                $("#employeeInfoEmptyText").text("No employee records are available yet.");
                showState("empty");
                return;
            }

            loadEmployee(nextId);
        }

        function loadList(preferredId) {
            showState("loading");
            $hero.prop("hidden", true);
            $workspace.prop("hidden", true);
            $empty.prop("hidden", true);

            ajax({ url: config.listUrl, method: "GET" })
                .done(function (response) {
                    employees = Array.isArray(response) ? response : [];
                    fillPicker(employees, preferredId);
                })
                .fail(function (xhr) {
                    if (xhr.status === 403 || xhr.status === 401) {
                        toast("error", "You do not have permission to view employees.");
                    } else {
                        toast("error", "Unable to load employees.");
                    }
                    current = null;
                    showState("empty");
                });
        }

        $picker.on("change", function () {
            loadEmployee(this.value);
        });

        $("#employeeInfoRefresh").on("click", function () {
            const selected = current ? current.id : $picker.val();
            loadList(selected || null);
        });

        $workspace.on("click", ".emp-tab-card[data-emp-tab]", function () {
            switchTab(this.dataset.empTab);
        });

        $("#employeeInfoTabSelect").on("change", function () {
            switchTab(this.value);
        });

        const params = new URLSearchParams(window.location.search);
        const requestedId = params.get("id");
        loadList(requestedId);
    });
})(window.jQuery);
