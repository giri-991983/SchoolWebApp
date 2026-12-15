'use strict';

// Manage Web Menus: list menus (all modules or one), add and edit them.

let menuFormValidation = null;

function loadMenus() {
    $.get('/Menus/Index', { handler: 'Menus', moduleId: $('#FilterModuleID').val() || 0 })
        .done(function (html) {
            $('#MenusContainer').html(html);
            initStaffDataTable('#MenuTable', {
                order: [[0, 'asc'], [1, 'asc'], [2, 'asc']],
                exportTitle: 'Web Menus',
                exportColumns: [0, 1, 2, 3, 4, 5, 6, 7],
                searchPlaceholder: 'Search Menu',
                emptyText: 'No menus yet. Use Add Menu to create one.',
                addText: 'Add Menu',
                onAdd: openAddMenu
            });
        })
        .fail(function (xhr) {
            staffAlert('error', 'Error', 'Failed to load menus: ' + (xhr.responseText || xhr.statusText));
        });
}

function resetMenuForm() {
    document.getElementById('menuForm').reset();
    if (menuFormValidation) {
        menuFormValidation.resetForm(true);
    }
}

function showMenuForm(title) {
    $('#menuOffcanvasLabel').text(title);
    bootstrap.Offcanvas.getOrCreateInstance(document.getElementById('menuOffcanvas')).show();
}

function openAddMenu() {
    resetMenuForm();
    $('#WebMenuID').val(0);
    // Start with the module chosen in the filter, if any.
    const moduleId = $('#FilterModuleID').val();
    if (moduleId && moduleId !== '0') {
        $('#ModuleID').val(moduleId);
    }
    $('#MenuActiveWrap').addClass('d-none');
    showMenuForm('Add Menu');
}

function editMenu(id) {
    $.get('/Menus/Index', { handler: 'Menu', id: id })
        .done(function (response) {
            if (!response.success) {
                staffAlert('warning', 'Not found', response.message);
                return;
            }
            resetMenuForm();
            const w = response.menu;
            $('#WebMenuID').val(w.webMenuID);
            $('#ModuleID').val(w.moduleID);
            $('#GroupName').val(w.groupName);
            $('#PageTitle').val(w.pageTitle);
            $('#PageUrl').val(w.pageUrl);
            $('#Controller').val(w.controller);
            $('#Action').val(w.action);
            $('#IconUrl').val(w.iconUrl);
            $('#ImageUrl').val(w.imageUrl);
            $('#PageDescription').val(w.pageDescription);
            $('#PageKeywords').val(w.pageKeywords);
            $('#SNo').val(w.sNo);
            $('#MenuIsActive').prop('checked', w.isActive === true);
            $('#MenuActiveWrap').removeClass('d-none');
            showMenuForm('Edit Menu');
        })
        .fail(function (xhr) {
            staffAlert('error', 'Error', 'Failed to load the menu: ' + (xhr.responseText || xhr.statusText));
        });
}

function saveMenu() {
    let data = $('#menuForm').serialize();
    if ($('#WebMenuID').val() !== '0' && !$('#MenuIsActive').is(':checked')) {
        data += '&isActive=false';
    }

    $.ajax({
        url: '/Menus/Index?handler=Save',
        type: 'POST',
        data: data,
        headers: { RequestVerificationToken: staffToken() },
        success: function (response) {
            if (response.success) {
                bootstrap.Offcanvas.getOrCreateInstance(document.getElementById('menuOffcanvas')).hide();
                staffToast(response.message);
                loadMenus();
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
    loadMenus();

    $('#menuFilterForm').on('submit', function (e) {
        e.preventDefault();
        loadMenus();
    });

    menuFormValidation = FormValidation.formValidation(document.getElementById('menuForm'), {
        fields: {
            ModuleID: { validators: { notEmpty: { message: 'Please select a module.' } } },
            PageTitle: {
                validators: {
                    notEmpty: { message: 'Please enter a page title.' },
                    stringLength: { max: 100, message: 'Page title must not exceed 100 characters.' }
                }
            },
            PageUrl: { validators: { notEmpty: { message: 'Please enter a page URL.' } } }
        },
        plugins: {
            trigger: new FormValidation.plugins.Trigger(),
            bootstrap5: new FormValidation.plugins.Bootstrap5({ eleValidClass: '', eleInvalidClass: 'is-invalid', rowSelector: '.form-floating' }),
            submitButton: new FormValidation.plugins.SubmitButton(),
            autoFocus: new FormValidation.plugins.AutoFocus()
        }
    }).on('core.form.valid', saveMenu);
});
