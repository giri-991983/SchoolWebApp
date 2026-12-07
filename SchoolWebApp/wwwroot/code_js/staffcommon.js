'use strict';

// Shared helpers for the Staff management pages.

function staffToken() {
    return $('input[name="__RequestVerificationToken"]').val();
}

function staffAlert(icon, title, text) {
    Swal.fire({
        icon: icon,
        title: title,
        text: text,
        customClass: { confirmButton: 'btn btn-primary waves-effect waves-light' },
        buttonsStyling: false
    });
}

function staffToast(text) {
    Swal.fire({ icon: 'success', title: 'Done', text: text, timer: 1500, showConfirmButton: false });
}

function staffEscape(value) {
    return $('<div>').text(value == null ? '' : value).html();
}

// DataTable with the same toolbar as the other pages: page length, search, Export and an Add button.
function initStaffDataTable(selector, options) {
    const $table = $(selector);
    if (!$table.length) {
        return null;
    }
    if ($.fn.DataTable.isDataTable(selector)) {
        $table.DataTable().destroy();
    }

    const exportOptions = { columns: options.exportColumns };
    const exportButton = function (extend, text, icon) {
        return { extend: extend, title: options.exportTitle, text: '<i class="' + icon + ' me-1"></i>' + text, className: 'dropdown-item', exportOptions: exportOptions };
    };

    return $table.DataTable({
        order: options.order || [[1, 'asc']],
        displayLength: 20,
        lengthMenu: [10, 20, 50, 100],
        dom:
            '<"row pb-2 pb-md-0"' +
            '<"col-md-2"<l>>' +
            '<"col-md-10"<"dt-action-buttons d-flex align-items-center justify-content-end flex-md-row flex-column gap-md-3 mb-3 mb-md-0"fB>>' +
            '>t' +
            '<"row"' +
            '<"col-sm-12 col-md-6"i>' +
            '<"col-sm-12 col-md-6"p>' +
            '>',
        language: {
            sLengthMenu: '_MENU_',
            search: '',
            searchPlaceholder: options.searchPlaceholder,
            emptyTable: options.emptyText || 'No records found',
            paginate: {
                next: '<i class="ri-arrow-right-s-line"></i>',
                previous: '<i class="ri-arrow-left-s-line"></i>'
            }
        },
        columnDefs: [{ targets: -1, orderable: false, searchable: false }],
        buttons: [
            {
                extend: 'collection',
                className: 'btn btn-outline-secondary dropdown-toggle me-4 waves-effect waves-light',
                text: '<i class="ri-download-line ri-16px me-1"></i> <span class="d-none d-sm-inline-block">Export</span>',
                buttons: [
                    exportButton('print', 'Print', 'ri-printer-line'),
                    exportButton('csv', 'Csv', 'ri-file-text-line'),
                    exportButton('excel', 'Excel', 'ri-file-excel-line'),
                    exportButton('pdf', 'Pdf', 'ri-file-pdf-line'),
                    exportButton('copy', 'Copy', 'ri-file-copy-line')
                ]
            },
            {
                text: '<i class="ri-add-line ri-16px me-0 me-sm-1_5"></i><span class="d-none d-sm-inline-block">' + options.addText + '</span>',
                className: 'add-new btn btn-primary waves-effect waves-light',
                action: options.onAdd
            }
        ],
        responsive: true
    });
}

function staffFilterValidation(form, fields, onValid) {
    return FormValidation.formValidation(form, {
        fields: fields,
        plugins: {
            trigger: new FormValidation.plugins.Trigger(),
            bootstrap5: new FormValidation.plugins.Bootstrap5({ eleValidClass: '', eleInvalidClass: 'is-invalid', rowSelector: '.form-floating' }),
            submitButton: new FormValidation.plugins.SubmitButton(),
            autoFocus: new FormValidation.plugins.AutoFocus()
        }
    }).on('core.form.valid', onValid);
}
