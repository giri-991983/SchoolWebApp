'use strict';

// Manage Modules: list, add and edit app modules.

let moduleFormValidation = null;

function loadModules() {
    $.get('/Menus/Modules', { handler: 'Modules' })
        .done(function (html) {
            $('#ModulesContainer').html(html);
            initStaffDataTable('#ModuleTable', {
                order: [[0, 'asc']],
                exportTitle: 'Modules',
                exportColumns: [0, 1, 2, 3, 4, 5, 6],
                searchPlaceholder: 'Search Module',
                emptyText: 'No modules yet. Use Add Module to create one.',
                addText: 'Add Module',
                onAdd: openAddModule
            });
        })
        .fail(function (xhr) {
            staffAlert('error', 'Error', 'Failed to load modules: ' + (xhr.responseText || xhr.statusText));
        });
}

function resetModuleForm() {
    document.getElementById('moduleForm').reset();
    if (moduleFormValidation) {
        moduleFormValidation.resetForm(true);
    }
}

function showModuleForm(title) {
    $('#moduleOffcanvasLabel').text(title);
    bootstrap.Offcanvas.getOrCreateInstance(document.getElementById('moduleOffcanvas')).show();
}

function openAddModule() {
    resetModuleForm();
    $('#ModuleID').val(0);
    $('#AppKey').val('Main');
    showModuleForm('Add Module');
}

function editModule(id) {
    $.get('/Menus/Modules', { handler: 'Module', id: id })
        .done(function (response) {
            if (!response.success) {
                staffAlert('warning', 'Not found', response.message);
                return;
            }
            resetModuleForm();
            const m = response.module;
            $('#ModuleID').val(m.moduleID);
            $('#ModuleName').val(m.moduleName);
            $('#DisplayName').val(m.displayName);
            $('#Description').val(m.description);
            $('#IconUrl').val(m.iconUrl);
            $('#HomeUrl').val(m.homeUrl);
            $('#AppKey').val(m.appKey);
            $('#SNo').val(m.sNo);
            $('#Scope').val(m.scope);
            showModuleForm('Edit Module');
        })
        .fail(function (xhr) {
            staffAlert('error', 'Error', 'Failed to load the module: ' + (xhr.responseText || xhr.statusText));
        });
}

function saveModule() {
    $.ajax({
        url: '/Menus/Modules?handler=Save',
        type: 'POST',
        data: $('#moduleForm').serialize(),
        headers: { RequestVerificationToken: staffToken() },
        success: function (response) {
            if (response.success) {
                bootstrap.Offcanvas.getOrCreateInstance(document.getElementById('moduleOffcanvas')).hide();
                staffToast(response.message);
                loadModules();
            } else {
                staffAlert('warning', 'Not saved', response.message);
            }
        },
        error: function (xhr) {
            staffAlert('error', 'Error', 'Failed to save: ' + (xhr.responseText || xhr.statusText));
        }
    });
}

$(function () {
    loadModules();

    moduleFormValidation = FormValidation.formValidation(document.getElementById('moduleForm'), {
        fields: {
            ModuleName: {
                validators: {
                    notEmpty: { message: 'Please enter a module name.' },
                    stringLength: { max: 100, message: 'Module name must not exceed 100 characters.' }
                }
            },
            AppKey: { validators: { notEmpty: { message: 'Please enter an app key.' } } }
        },
        plugins: {
            trigger: new FormValidation.plugins.Trigger(),
            bootstrap5: new FormValidation.plugins.Bootstrap5({ eleValidClass: '', eleInvalidClass: 'is-invalid', rowSelector: '.form-floating' }),
            submitButton: new FormValidation.plugins.SubmitButton(),
            autoFocus: new FormValidation.plugins.AutoFocus()
        }
    }).on('core.form.valid', saveModule);
});
