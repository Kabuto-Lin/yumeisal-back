/*!
 * sweetalert2 v6.4.2
 * Released under the MIT License.
 */
(function (global, factory) {
	typeof exports === 'object' && typeof module !== 'undefined' ? module.exports = factory() :
	typeof define === 'function' && define.amd ? define(factory) :
	(global.Sweetalert2 = factory());
}(this, (function () { 'use strict';

var defaultParams = {
  title: '',
  titleText: '',
  text: '',
  html: '',
  type: null,
  customClass: '',
  target: 'body',
  animation: true,
  allowOutsideClick: true,
  allowEscapeKey: true,
  allowEnterKey: true,
  showConfirmButton: true,
  showCancelButton: false,
  preConfirm: null,
  confirmButtonText: 'OK',
  confirmButtonColor: '#3085d6',
  confirmButtonClass: null,
  cancelButtonText: 'Cancel',
  cancelButtonColor: '#aaa',
  cancelButtonClass: null,
  buttonsStyling: true,
  reverseButtons: false,
  focusCancel: false,
  showCloseButton: false,
  showLoaderOnConfirm: false,
  imageUrl: null,
  imageWidth: null,
  imageHeight: null,
  imageClass: null,
  timer: null,
  width: 500,
  padding: 20,
  background: '#fff',
  input: null,
  inputPlaceholder: '',
  inputValue: '',
  inputOptions: {},
  inputAutoTrim: true,
  inputClass: null,
  inputAttributes: {},
  inputValidator: null,
  progressSteps: [],
  currentProgressStep: null,
  progressStepsDistance: '40px',
  onOpen: null,
  onClose: null
};

var swalPrefix = 'swal2-';

var prefix = function prefix(items) {
  var result = {};
  for (var i in items) {
    result[items[i]] = swalPrefix + items[i];
  }
  return result;
};

var swalClasses = prefix(['container', 'shown', 'iosfix', 'modal', 'overlay', 'fade', 'show', 'hide', 'noanimation', 'close', 'title', 'content', 'spacer', 'confirm', 'cancel', 'icon', 'image', 'input', 'file', 'range', 'select', 'radio', 'checkbox', 'textarea', 'inputerror', 'validationerror', 'progresssteps', 'activeprogressstep', 'progresscircle', 'progressline', 'loading', 'styled']);

var iconTypes = prefix(['success', 'warning', 'info', 'question', 'error']);

/*
 * Set hover, active and focus-states for buttons (source: http://www.sitepoint.com/javascript-generate-lighter-darker-color)
 */
var colorLuminance = function colorLuminance(hex, lum) {
  // Validate hex string
  hex = String(hex).replace(/[^0-9a-f]/gi, '');
  if (hex.length < 6) {
    hex = hex[0] + hex[0] + hex[1] + hex[1] + hex[2] + hex[2];
  }
  lum = lum || 0;

  // Convert to decimal and change luminosity
  var rgb = '#';
  for (var i = 0; i < 3; i++) {
    var c = parseInt(hex.substr(i * 2, 2), 16);
    c = Math.round(Math.min(Math.max(0, c + c * lum), 255)).toString(16);
    rgb += ('00' + c).substr(c.length);
  }

  return rgb;
};

/* global MouseEvent */

// Remember state in cases where opening and handling a modal will fiddle with it.
var states = {
  previousWindowKeyDown: null,
  previousActiveElement: null,
  previousBodyPadding: null
};

/*
 * Add modal + overlay to DOM
 */
var init = function init(params) {
  if (typeof document === 'undefined') {
    console.error('SweetAlert2 requires document to initialize');
    return;
  }

  var container = document.createElement('div');
  container.className = swalClasses.container;
  container.innerHTML = sweetHTML;

  var targetElement = document.querySelector(params.target);
  if (!targetElement) {
    console.warn('SweetAlert2: Can\'t find the target "' + params.target + '"');
    targetElement = document.body;
  }
  targetElement.appendChild(container);

  var modal = getModal();
  var input = getChildByClass(modal, swalClasses.input);
  var file = getChildByClass(modal, swalClasses.file);
  var range = modal.querySelector('.' + swalClasses.range + ' input');
  var rangeOutput = modal.querySelector('.' + swalClasses.range + ' output');
  var select = getChildByClass(modal, swalClasses.select);
  var checkbox = modal.querySelector('.' + swalClasses.checkbox + ' input');
  var textarea = getChildByClass(modal, swalClasses.textarea);

  input.oninput = function () {
    sweetAlert.resetValidationError();
  };

  input.onkeydown = function (event) {
    setTimeout(function () {
      if (event.keyCode === 13 && params.allowEnterKey) {
        event.stopPropagation();
        sweetAlert.clickConfirm();
      }
    }, 0);
  };

  file.onchange = function () {
    sweetAlert.resetValidationError();
  };

  range.oninput = function () {
    sweetAlert.resetValidationError();
    rangeOutput.value = range.value;
  };

  range.onchange = function () {
    sweetAlert.resetValidationError();
    range.previousSibling.value = range.value;
  };

  select.onchange = function () {
    sweetAlert.resetValidationError();
  };

  checkbox.onchange = function () {
    sweetAlert.resetValidationError();
  };

  textarea.oninput = function () {
    sweetAlert.resetValidationError();
  };

  return modal;
};

/*
 * Manipulate DOM
 */

var sweetHTML = ('\n <div  role="dialog" aria-labelledby="modalTitleId" aria-describedby="modalContentId" class="' + swalClasses.modal + '" tabIndex="-1" >\n   <ul class="' + swalClasses.progresssteps + '"></ul>\n   <div class="' + swalClasses.icon + ' ' + iconTypes.error + '">\n     <span class="x-mark"><span class="line left"></span><span class="line right"></span></span>\n   </div>\n   <div class="' + swalClasses.icon + ' ' + iconTypes.question + '">?</div>\n   <div class="' + swalClasses.icon + ' ' + iconTypes.warning + '">!</div>\n   <div class="' + swalClasses.icon + ' ' + iconTypes.info + '">i</div>\n   <div class="' + swalClasses.icon + ' ' + iconTypes.success + '">\n     <span class="line tip"></span> <span class="line long"></span>\n     <div class="placeholder"></div> <div class="fix"></div>\n   </div>\n   <img class="' + swalClasses.image + '">\n   <h2 class="' + swalClasses.title + '" id="modalTitleId"></h2>\n   <div id="modalContentId" class="' + swalClasses.content + '"></div>\n   <input class="' + swalClasses.input + '">\n   <input type="file" class="' + swalClasses.file + '">\n   <div class="' + swalClasses.range + '">\n     <output></output>\n     <input type="range">\n   </div>\n   <select class="' + swalClasses.select + '"></select>\n   <div class="' + swalClasses.radio + '"></div>\n   <label for="' + swalClasses.checkbox + '" class="' + swalClasses.checkbox + '">\n     <input type="checkbox">\n   </label>\n   <textarea class="' + swalClasses.textarea + '"></textarea>\n   <div class="' + swalClasses.validationerror + '"></div>\n   <hr class="' + swalClasses.spacer + '">\n   <button type="button" role="button" tabIndex="0" class="' + swalClasses.confirm + '">OK</button>\n   <button type="button" role="button" tabIndex="0" class="' + swalClasses.cancel + '">Cancel</button>\n   <span class="' + swalClasses.close + '">&times;</span>\n </div>\n').replace(/(^|\n)\s*/g, '');

var getContainer = function getContainer() {
  return document.body.querySelector('.' + swalClasses.container);
};

var getModal = function getModal() {
  return getContainer() ? getContainer().querySelector('.' + swalClasses.modal) : null;
};

var getIcons = function getIcons() {
  var modal = getModal();
  return modal.querySelectorAll('.' + swalClasses.icon);
};

var elementByClass = function elementByClass(className) {
  return getContainer() ? getContainer().querySelector('.' + className) : null;
};

var getTitle = function getTitle() {
  return elementByClass(swalClasses.title);
};

var getContent = function getContent() {
  return elementByClass(swalClasses.content);
};

var getImage = function getImage() {
  return elementByClass(swalClasses.image);
};

var getSpacer = function getSpacer() {
  return elementByClass(swalClasses.spacer);
};

var getProgressSteps = function getProgressSteps() {
  return elementByClass(swalClasses.progresssteps);
};

var getValidationError = function getValidationError() {
  return elementByClass(swalClasses.validationerror);
};

var getConfirmButton = function getConfirmButton() {
  return elementByClass(swalClasses.confirm);
};

var getCancelButton = function getCancelButton() {
  return elementByClass(swalClasses.cancel);
};

var getCloseButton = function getCloseButton() {
  return elementByClass(swalClasses.close);
};

var getFocusableElements = function getFocusableElements(focusCancel) {
  var buttons = [getConfirmButton(), getCancelButton()];
  if (focusCancel) {
    buttons.reverse();
  }
  return buttons.concat(Array.prototype.slice.call(getModal().querySelectorAll('button:not([class^=' + swalPrefix + ']), input:not([type=hidden]), textarea, select')));
};

var hasClass = function hasClass(elem, className) {
  if (elem.classList) {
    return elem.classList.contains(className);
  }
  return false;
};

var focusInput = function focusInput(input) {
  input.focus();

  // place cursor at end of text in text input
  if (input.type !== 'file') {
    // http://stackoverflow.com/a/2345915/1331425
    var val = input.value;
    input.value = '';
    input.value = val;
  }
};

var addClass = function addClass(elem, className) {
  if (!elem || !className) {
    return;
  }
  var classes = className.split(/\s+/).filter(Boolean);
  classes.forEach(function (className) {
    elem.classList.add(className);
  });
};

var removeClass = function removeClass(elem, className) {
  if (!elem || !className) {
    return;
  }
  var classes = className.split(/\s+/).filter(Boolean);
  classes.forEach(function (className) {
    elem.classList.remove(className);
  });
};

var getChildByClass = function getChildByClass(elem, className) {
  for (var i = 0; i < elem.childNodes.length; i++) {
    if (hasClass(elem.childNodes[i], className)) {
      return elem.childNodes[i];
    }
  }
};

var show = function show(elem, display) {
  if (!display) {
    display = 'block';
  }
  elem.style.opacity = '';
  elem.style.display = display;
};

var hide = function hide(elem) {
  elem.style.opacity = '';
  elem.style.display = 'none';
};

var empty = function empty(elem) {
  while (elem.firstChild) {
    elem.removeChild(elem.firstChild);
  }
};

// borrowed from jqeury $(elem).is(':visible') implementation
var isVisible = function isVisible(elem) {
  return elem.offsetWidth || elem.offsetHeight || elem.getClientRects().length;
};

var removeStyleProperty = function removeStyleProperty(elem, property) {
  if (elem.style.removeProperty) {
    elem.style.removeProperty(property);
  } else {
    elem.style.removeAttribute(property);
  }
};

var fireClick = function fireClick(node) {
  if (!isVisible(node)) {
    return false;
  }

  // Taken from http://www.nonobtrusive.com/2011/11/29/programatically-fire-crossbrowser-click-event-with-javascript/
  // Then fixed for today's Chrome browser.
  if (typeof MouseEvent === 'function') {
    // Up-to-date approach
    var mevt = new MouseEvent('click', {
      view: window,
      bubbles: false,
      cancelable: true
    });
    node.dispatchEvent(mevt);
  } else if (document.createEvent) {
    // Fallback
    var evt = document.createEvent('MouseEvents');
    evt.initEvent('click', false, false);
    node.dispatchEvent(evt);
  } else if (document.createEventObject) {
    node.fireEvent('onclick');
  } else if (typeof node.onclick === 'function') {
    node.onclick();
  }
};

var animationEndEvent = function () {
  var testEl = document.createElement('div');
  var transEndEventNames = {
    'WebkitAnimation': 'webkitAnimationEnd',
    'OAnimation': 'oAnimationEnd oanimationend',
    'msAnimation': 'MSAnimationEnd',
    'animation': 'animationend'
  };
  for (var i in transEndEventNames) {
    if (transEndEventNames.hasOwnProperty(i) && testEl.style[i] !== undefined) {
      return transEndEventNames[i];
    }
  }

  return false;
}();

// Reset previous window keydown handler and focued element
var resetPrevState = function resetPrevState() {
  window.onkeydown = states.previousWindowKeyDown;
  if (states.previousActiveElement && states.previousActiveElement.focus) {
    var x = window.scrollX;
    var y = window.scrollY;
    states.previousActiveElement.focus();
    if (x && y) {
      // IE has no scrollX/scrollY support
      window.scrollTo(x, y);
    }
  }
};

// Measure width of scrollbar
// https://github.com/twbs/bootstrap/blob/master/js/modal.js#L279-L286
var measureScrollbar = function measureScrollbar() {
  var supportsTouch = 'ontouchstart' in window || navigator.msMaxTouchPoints;
  if (supportsTouch) {
    return 0;
  }
  var scrollDiv = document.createElement('div');
  scrollDiv.style.width = '50px';
  scrollDiv.style.height = '50px';
  scrollDiv.style.overflow = 'scroll';
  document.body.appendChild(scrollDiv);
  var scrollbarWidth = scrollDiv.offsetWidth - scrollDiv.clientWidth;
  document.body.removeChild(scrollDiv);
  return scrollbarWidth;
};

// JavaScript Debounce Function
// Simplivied version of https://davidwalsh.name/javascript-debounce-function
var debounce = function debounce(func, wait) {
  var timeout = void 0;
  return function () {
    var later = function later() {
      timeout = null;
      func();
    };
    clearTimeout(timeout);
    timeout = setTimeout(later, wait);
  };
};

var _typeof = typeof Symbol === "function" && typeof Symbol.iterator === "symbol" ? function (obj) {
  return typeof obj;
} : function (obj) {
  return obj && typeof Symbol === "function" && obj.constructor === Symbol && obj !== Symbol.prototype ? "symbol" : typeof obj;
};





















var _extends = Object.assign || function (target) {
  for (var i = 1; i < arguments.length; i++) {
    var source = arguments[i];

    for (var key in source) {
      if (Object.prototype.hasOwnProperty.call(source, key)) {
        target[key] = source[key];
      }
    }
  }

  return target;
};

var modalParams = _extends({}, defaultParams);
var queue = [];
var swal2Observer = void 0;

/*
 * Set type, text and actions on modal
 */
var setParameters = function setParameters(params) {
  var modal = getModal() || init(params);

  for (var param in params) {
    if (!defaultParams.hasOwnProperty(param) && param !== 'extraParams') {
      console.warn('SweetAlert2: Unknown parameter "' + param + '"');
    }
  }

  // set modal width and margin-left
  modal.style.width = typeof params.width === 'number' ? params.width + 'px' : params.width;

  modal.style.padding = params.padding + 'px';
  modal.style.background = params.background;

  var title = getTitle();
  var content = getContent();
  var confirmButton = getConfirmButton();
  var cancelButton = getCancelButton();
  var closeButton = getCloseButton();

  // Title
  if (params.titleText) {
    title.innerText = params.titleText;
  } else {
    title.innerHTML = params.title.split('\n').join('<br>');
  }

  // Content
  if (params.text || params.html) {
    if (_typeof(params.html) === 'object') {
      content.innerHTML = '';
      if (0 in params.html) {
        for (var i = 0; i in params.html; i++) {
          content.appendChild(params.html[i].cloneNode(true));
        }
      } else {
        content.appendChild(params.html.cloneNode(true));
      }
    } else if (params.html) {
      content.innerHTML = params.html;
    } else if (params.text) {
      content.textContent = params.text;
    }
    show(content);
  } else {
    hide(content);
  }

  // Close button
  if (params.showCloseButton) {
    show(closeButton);
  } else {
    hide(closeButton);
  }

  // Custom Class
  modal.className = swalClasses.modal;
  if (params.customClass) {
    addClass(modal, params.customClass);
  }

  // Progress steps
  var progressStepsContainer = getProgressSteps();
  var currentProgressStep = parseInt(params.currentProgressStep === null ? sweetAlert.getQueueStep() : params.currentProgressStep, 10);
  if (params.progressSteps.length) {
    show(progressStepsContainer);
    empty(progressStepsContainer);
    if (currentProgressStep >= params.progressSteps.length) {
      console.warn('SweetAlert2: Invalid currentProgressStep parameter, it should be less than progressSteps.length ' + '(currentProgressStep like JS arrays starts from 0)');
    }
    params.progressSteps.forEach(function (step, index) {
      var circle = document.createElement('li');
      addClass(circle, swalClasses.progresscircle);
      circle.innerHTML = step;
      if (index === currentProgressStep) {
        addClass(circle, swalClasses.activeprogressstep);
      }
      progressStepsContainer.appendChild(circle);
      if (index !== params.progressSteps.length - 1) {
        var line = document.createElement('li');
        addClass(line, swalClasses.progressline);
        line.style.width = params.progressStepsDistance;
        progressStepsContainer.appendChild(line);
      }
    });
  } else {
    hide(progressStepsContainer);
  }

  // Icon
  var icons = getIcons();
  for (var _i = 0; _i < icons.length; _i++) {
    hide(icons[_i]);
  }
  if (params.type) {
    var validType = false;
    for (var iconType in iconTypes) {
      if (params.type === iconType) {
        validType = true;
        break;
      }
    }
    if (!validType) {
      console.error('SweetAlert2: Unknown alert type: ' + params.type);
      return false;
    }
    var icon = modal.querySelector('.' + swalClasses.icon + '.' + iconTypes[params.type]);
    show(icon);

    // Animate icon
    switch (params.type) {
      case 'success':
        addClass(icon, 'animate');
        addClass(icon.querySelector('.tip'), 'animate-success-tip');
        addClass(icon.querySelector('.long'), 'animate-success-long');
        break;
      case 'error':
        addClass(icon, 'animate-error-icon');
        addClass(icon.querySelector('.x-mark'), 'animate-x-mark');
        break;
      case 'warning':
        addClass(icon, 'pulse-warning');
        break;
      default:
        break;
    }
  }

  // Custom image
  var image = getImage();
  if (params.imageUrl) {
    image.setAttribute('src', params.imageUrl);
    show(image);

    if (params.imageWidth) {
      image.setAttribute('width', params.imageWidth);
    } else {
      image.removeAttribute('width');
    }

    if (params.imageHeight) {
      image.setAttribute('height', params.imageHeight);
    } else {
      image.removeAttribute('height');
    }

    image.className = swalClasses.image;
    if (params.imageClass) {
      addClass(image, params.imageClass);
    }
  } else {
    hide(image);
  }

  // Cancel button
  if (params.showCancelButton) {
    cancelButton.style.display = 'inline-block';
  } else {
    hide(cancelButton);
  }

  // Confirm button
  if (params.showConfirmButton) {
    removeStyleProperty(confirmButton, 'display');
  } else {
    hide(confirmButton);
  }

  // Buttons spacer
  var spacer = getSpacer();
  if (!params.showConfirmButton && !params.showCancelButton) {
    hide(spacer);
  } else {
    show(spacer);
  }

  // Edit text on cancel and confirm buttons
  confirmButton.innerHTML = params.confirmButtonText;
  cancelButton.innerHTML = params.cancelButtonText;

  // Set buttons to selected background colors
  if (params.buttonsStyling) {
    confirmButton.style.backgroundColor = params.confirmButtonColor;
    cancelButton.style.backgroundColor = params.cancelButtonColor;
  }

  // Add buttons custom classes
  confirmButton.className = swalClasses.confirm;
  addClass(confirmButton, params.confirmButtonClass);
  cancelButton.className = swalClasses.cancel;
  addClass(cancelButton, params.cancelButtonClass);

  // Buttons styling
  if (params.buttonsStyling) {
    addClass(confirmButton, swalClasses.styled);
    addClass(cancelButton, swalClasses.styled);
  } else {
    removeClass(confirmButton, swalClasses.styled);
    removeClass(cancelButton, swalClasses.styled);

    confirmButton.style.backgroundColor = confirmButton.style.borderLeftColor = confirmButton.style.borderRightColor = '';
    cancelButton.style.backgroundColor = cancelButton.style.borderLeftColor = cancelButton.style.borderRightColor = '';
  }

  // CSS animation
  if (params.animation === true) {
    removeClass(modal, swalClasses.noanimation);
  } else {
    addClass(modal, swalClasses.noanimation);
  }
};

/*
 * Animations
 */
var openModal = function openModal(animation, onComplete) {
  var container = getContainer();
  var modal = getModal();

  if (animation) {
    addClass(modal, swalClasses.show);
    addClass(container, swalClasses.fade);
    removeClass(modal, swalClasses.hide);
  } else {
    removeClass(modal, swalClasses.fade);
  }
  show(modal);

  // scrolling is 'hidden' until animation is done, after that 'auto'
  container.style.overflowY = 'hidden';
  if (animationEndEvent && !hasClass(modal, swalClasses.noanimation)) {
    modal.addEventListener(animationEndEvent, function swalCloseEventFinished() {
      modal.removeEventListener(animationEndEvent, swalCloseEventFinished);
      container.style.overflowY = 'auto';
    });
  } else {
    container.style.overflowY = 'auto';
  }

  addClass(document.documentElement, swalClasses.shown);
  addClass(document.body, swalClasses.shown);
  addClass(container, swalClasses.shown);
  fixScrollbar();
  iOSfix();
  states.previousActiveElement = document.activeElement;
  if (onComplete !== null && typeof onComplete === 'function') {
    setTimeout(function () {
      onComplete(modal);
    });
  }
};

var fixScrollbar = function fixScrollbar() {
  // for queues, do not do this more than once
  if (states.previousBodyPadding !== null) {
    return;
  }
  // if the body has overflow
  if (document.body.scrollHeight > window.innerHeight) {
    // add padding so the content doesn't shift after removal of scrollbar
    states.previousBodyPadding = document.body.style.paddingRight;
    document.body.style.paddingRight = measureScrollbar() + 'px';
  }
};

var undoScrollbar = function undoScrollbar() {
  if (states.previousBodyPadding !== null) {
    document.body.style.paddingRight = states.previousBodyPadding;
    states.previousBodyPadding = null;
  }
};

// Fix iOS scrolling http://stackoverflow.com/q/39626302/1331425
var iOSfix = function iOSfix() {
  var iOS = /iPad|iPhone|iPod/.test(navigator.userAgent) && !window.MSStream;
  if (iOS && !hasClass(document.body, swalClasses.iosfix)) {
    var offset = document.body.scrollTop;
    document.body.style.top = offset * -1 + 'px';
    addClass(document.body, swalClasses.iosfix);
  }
};

var undoIOSfix = function undoIOSfix() {
  if (hasClass(document.body, swalClasses.iosfix)) {
    var offset = parseInt(document.body.style.top, 10);
    removeClass(document.body, swalClasses.iosfix);
    document.body.style.top = '';
    document.body.scrollTop = offset * -1;
  }
};

// SweetAlert entry point
var sweetAlert = function sweetAlert() {
  for (var _len = arguments.length, args = Array(_len), _key = 0; _key < _len; _key++) {
    args[_key] = arguments[_key];
  }

  if (args[0] === undefined) {
    console.error('SweetAlert2 expects at least 1 attribute!');
    return false;
  }

  var params = _extends({}, modalParams);

  switch (_typeof(args[0])) {
    case 'string':
      params.title = args[0];
      params.html = args[1];
      params.type = args[2];

      break;

    case 'object':
      _extends(params, args[0]);
      params.extraParams = args[0].extraParams;

      if (params.input === 'email' && params.inputValidator === null) {
        params.inputValidator = function (email) {
          return new Promise(function (resolve, reject) {
            var emailRegex = /^[a-zA-Z0-9.+_-]+@[a-zA-Z0-9.-]+\.[a-zA-Z]{2,6}$/;
            if (emailRegex.test(email)) {
              resolve();
            } else {
              reject('Invalid email address');
            }
          });
        };
      }
      break;

    default:
      console.error('SweetAlert2: Unexpected type of argument! Expected "string" or "object", got ' + _typeof(args[0]));
      return false;
  }

  setParameters(params);

  var container = getContainer();
  var modal = getModal();

  return new Promise(function (resolve, reject) {
    // Close on timer
    if (params.timer) {
      modal.timeout = setTimeout(function () {
        sweetAlert.closeModal(params.onClose);
        reject('timer');
      }, params.timer);
    }

    // Get input element by specified type or, if type isn't specified, by params.input
    var getInput = function getInput(inputType) {
      inputType = inputType || params.input;
      if (!inputType) {
        return null;
      }
      switch (inputType) {
        case 'select':
        case 'textarea':
        case 'file':
          return getChildByClass(modal, swalClasses[inputType]);
        case 'checkbox':
          return modal.querySelector('.' + swalClasses.checkbox + ' input');
        case 'radio':
          return modal.querySelector('.' + swalClasses.radio + ' input:checked') || modal.querySelector('.' + swalClasses.radio + ' input:first-child');
        case 'range':
          return modal.querySelector('.' + swalClasses.range + ' input');
        default:
          return getChildByClass(modal, swalClasses.input);
      }
    };

    // Get the value of the modal input
    var getInputValue = function getInputValue() {
      var input = getInput();
      if (!input) {
        return null;
      }
      switch (params.input) {
        case 'checkbox':
          return input.checked ? 1 : 0;
        case 'radio':
          return input.checked ? input.value : null;
        case 'file':
          return input.files.length ? input.files[0] : null;
        default:
          return params.inputAutoTrim ? input.value.trim() : input.value;
      }
    };

    // input autofocus
    if (params.input) {
      setTimeout(function () {
        var input = getInput();
        if (input) {
          focusInput(input);
        }
      }, 0);
    }

    var confirm = function confirm(value) {
      if (params.showLoaderOnConfirm) {
        sweetAlert.showLoading();
      }

      if (params.preConfirm) {
        params.preConfirm(value, params.extraParams).then(function (preConfirmValue) {
          sweetAlert.closeModal(params.onClose);
          resolve(preConfirmValue || value);
        }, function (error) {
          sweetAlert.hideLoading();
          if (error) {
            sweetAlert.showValidationError(error);
          }
        });
      } else {
        sweetAlert.closeModal(params.onClose);
        resolve(value);
      }
    };

    // Mouse interactions
    var onButtonEvent = function onButtonEvent(event) {
      var e = event || window.event;
      var target = e.target || e.srcElement;
      var confirmButton = getConfirmButton();
      var cancelButton = getCancelButton();
      var targetedConfirm = confirmButton === target || confirmButton.contains(target);
      var targetedCancel = cancelButton === target || cancelButton.contains(target);

      switch (e.type) {
        case 'mouseover':
        case 'mouseup':
          if (params.buttonsStyling) {
            if (targetedConfirm) {
              confirmButton.style.backgroundColor = colorLuminance(params.confirmButtonColor, -0.1);
            } else if (targetedCancel) {
              cancelButton.style.backgroundColor = colorLuminance(params.cancelButtonColor, -0.1);
            }
          }
          break;
        case 'mouseout':
          if (params.buttonsStyling) {
            if (targetedConfirm) {
              confirmButton.style.backgroundColor = params.confirmButtonColor;
            } else if (targetedCancel) {
              cancelButton.style.backgroundColor = params.cancelButtonColor;
            }
          }
          break;
        case 'mousedown':
          if (params.buttonsStyling) {
            if (targetedConfirm) {
              confirmButton.style.backgroundColor = colorLuminance(params.confirmButtonColor, -0.2);
            } else if (targetedCancel) {
              cancelButton.style.backgroundColor = colorLuminance(params.cancelButtonColor, -0.2);
            }
          }
          break;
        case 'click':
          // Clicked 'confirm'
          if (targetedConfirm && sweetAlert.isVisible()) {
            sweetAlert.disableButtons();
            if (params.input) {
              (function () {
                var inputValue = getInputValue();

                if (params.inputValidator) {
                  sweetAlert.disableInput();
                  params.inputValidator(inputValue, params.extraParams).then(function () {
                    sweetAlert.enableButtons();
                    sweetAlert.enableInput();
                    confirm(inputValue);
                  }, function (error) {
                    sweetAlert.enableButtons();
                    sweetAlert.enableInput();
                    if (error) {
                      sweetAlert.showValidationError(error);
                    }
                  });
                } else {
                  confirm(inputValue);
                }
              })();
            } else {
              confirm(true);
            }

            // Clicked 'cancel'
          } else if (targetedCancel && sweetAlert.isVisible()) {
            sweetAlert.disableButtons();
            sweetAlert.closeModal(params.onClose);
            reject('cancel');
          }
          break;
        default:
      }
    };

    var buttons = modal.querySelectorAll('button');
    for (var i = 0; i < buttons.length; i++) {
      buttons[i].onclick = onButtonEvent;
      buttons[i].onmouseover = onButtonEvent;
      buttons[i].onmouseout = onButtonEvent;
      buttons[i].onmousedown = onButtonEvent;
    }

    // Closing modal by close button
    getCloseButton().onclick = function () {
      sweetAlert.closeModal(params.onClose);
      reject('close');
    };

    // Closing modal by overlay click
    container.onclick = function (e) {
      if (e.target !== container) {
        return;
      }
      if (params.allowOutsideClick) {
        sweetAlert.closeModal(params.onClose);
        reject('overlay');
      }
    };

    var confirmButton = getConfirmButton();
    var cancelButton = getCancelButton();

    // Reverse buttons (Confirm on the right side)
    if (params.reverseButtons) {
      confirmButton.parentNode.insertBefore(cancelButton, confirmButton);
    } else {
      confirmButton.parentNode.insertBefore(confirmButton, cancelButton);
    }

    // Focus handling
    var setFocus = function setFocus(index, increment) {
      var focusableElements = getFocusableElements(params.focusCancel);
      // search for visible elements and select the next possible match
      for (var _i2 = 0; _i2 < focusableElements.length; _i2++) {
        index = index + increment;

        // rollover to first item
        if (index === focusableElements.length) {
          index = 0;

          // go to last item
        } else if (index === -1) {
          index = focusableElements.length - 1;
        }

        // determine if element is visible
        var el = focusableElements[index];
        if (isVisible(el)) {
          return el.focus();
        }
      }
    };

    var handleKeyDown = function handleKeyDown(event) {
      var e = event || window.event;
      var keyCode = e.keyCode || e.which;

      if ([9, 13, 32, 27].indexOf(keyCode) === -1) {
        // Don't do work on keys we don't care about.
        return;
      }

      var targetElement = e.target || e.srcElement;

      var focusableElements = getFocusableElements(params.focusCancel);
      var btnIndex = -1; // Find the button - note, this is a nodelist, not an array.
      for (var _i3 = 0; _i3 < focusableElements.length; _i3++) {
        if (targetElement === focusableElements[_i3]) {
          btnIndex = _i3;
          break;
        }
      }

      // TAB
      if (keyCode === 9) {
        if (!e.shiftKey) {
          // Cycle to the next button
          setFocus(btnIndex, 1);
        } else {
          // Cycle to the prev button
          setFocus(btnIndex, -1);
        }
        e.stopPropagation();
        e.preventDefault();

        // ENTER/SPACE
      } else if (keyCode === 13 || keyCode === 32) {
        if (btnIndex === -1 && params.allowEnterKey) {
          // ENTER/SPACE clicked outside of a button.
          if (params.focusCancel) {
            fireClick(cancelButton, e);
          } else {
            fireClick(confirmButton, e);
          }
        }
        // ESC
      } else if (keyCode === 27 && params.allowEscapeKey === true) {
        sweetAlert.closeModal(params.onClose);
        reject('esc');
      }
    };

    states.previousWindowKeyDown = window.onkeydown;
    window.onkeydown = handleKeyDown;

    // Loading state
    if (params.buttonsStyling) {
      confirmButton.style.borderLeftColor = params.confirmButtonColor;
      confirmButton.style.borderRightColor = params.confirmButtonColor;
    }

    /**
     * Show spinner instead of Confirm button and disable Cancel button
     */
    sweetAlert.showLoading = sweetAlert.enableLoading = function () {
      show(getSpacer());
      show(confirmButton, 'inline-block');
      addClass(confirmButton, swalClasses.loading);
      addClass(modal, swalClasses.loading);
      confirmButton.disabled = true;
      cancelButton.disabled = true;
    };

    /**
     * Show spinner instead of Confirm button and disable Cancel button
     */
    sweetAlert.hideLoading = sweetAlert.disableLoading = function () {
      if (!params.showConfirmButton) {
        hide(confirmButton);
        if (!params.showCancelButton) {
          hide(getSpacer());
        }
      }
      removeClass(confirmButton, swalClasses.loading);
      removeClass(modal, swalClasses.loading);
      confirmButton.disabled = false;
      cancelButton.disabled = false;
    };

    sweetAlert.getTitle = function () {
      return getTitle();
    };
    sweetAlert.getContent = function () {
      return getContent();
    };
    sweetAlert.getInput = function () {
      return getInput();
    };
    sweetAlert.getImage = function () {
      return getImage();
    };
    sweetAlert.getConfirmButton = function () {
      return getConfirmButton();
    };
    sweetAlert.getCancelButton = function () {
      return getCancelButton();
    };

    sweetAlert.enableButtons = function () {
      confirmButton.disabled = false;
      cancelButton.disabled = false;
    };

    sweetAlert.disableButtons = function () {
      confirmButton.disabled = true;
      cancelButton.disabled = true;
    };

    sweetAlert.enableConfirmButton = function () {
      confirmButton.disabled = false;
    };

    sweetAlert.disableConfirmButton = function () {
      confirmButton.disabled = true;
    };

    sweetAlert.enableInput = function () {
      var input = getInput();
      if (!input) {
        return false;
      }
      if (input.type === 'radio') {
        var radiosContainer = input.parentNode.parentNode;
        var radios = radiosContainer.querySelectorAll('input');
        for (var _i4 = 0; _i4 < radios.length; _i4++) {
          radios[_i4].disabled = false;
        }
      } else {
        input.disabled = false;
      }
    };

    sweetAlert.disableInput = function () {
      var input = getInput();
      if (!input) {
        return false;
      }
      if (input && input.type === 'radio') {
        var radiosContainer = input.parentNode.parentNode;
        var radios = radiosContainer.querySelectorAll('input');
        for (var _i5 = 0; _i5 < radios.length; _i5++) {
          radios[_i5].disabled = true;
        }
      } else {
        input.disabled = true;
      }
    };

    // Set modal min-height to disable scrolling inside the modal
    sweetAlert.recalculateHeight = debounce(function () {
      var modal = getModal();
      if (!modal) {
        return;
      }
      var prevState = modal.style.display;
      modal.style.minHeight = '';
      show(modal);
      modal.style.minHeight = modal.scrollHeight + 1 + 'px';
      modal.style.display = prevState;
    }, 50);

    // Show block with validation error
    sweetAlert.showValidationError = function (error) {
      var validationError = getValidationError();
      validationError.innerHTML = error;
      show(validationError);

      var input = getInput();
      if (input) {
        focusInput(input);
        addClass(input, swalClasses.inputerror);
      }
    };

    // Hide block with validation error
    sweetAlert.resetValidationError = function () {
      var validationError = getValidationError();
      hide(validationError);
      sweetAlert.recalculateHeight();

      var input = getInput();
      if (input) {
        removeClass(input, swalClasses.inputerror);
      }
    };

    sweetAlert.getProgressSteps = function () {
      return params.progressSteps;
    };

    sweetAlert.setProgressSteps = function (progressSteps) {
      params.progressSteps = progressSteps;
      setParameters(params);
    };

    sweetAlert.showProgressSteps = function () {
      show(getProgressSteps());
    };

    sweetAlert.hideProgressSteps = function () {
      hide(getProgressSteps());
    };

    sweetAlert.enableButtons();
    sweetAlert.hideLoading();
    sweetAlert.resetValidationError();

    // inputs
    var inputTypes = ['input', 'file', 'range', 'select', 'radio', 'checkbox', 'textarea'];
    var input = void 0;
    for (var _i6 = 0; _i6 < inputTypes.length; _i6++) {
      var inputClass = swalClasses[inputTypes[_i6]];
      var inputContainer = getChildByClass(modal, inputClass);
      input = getInput(inputTypes[_i6]);

      // set attributes
      if (input) {
        for (var j in input.attributes) {
          if (input.attributes.hasOwnProperty(j)) {
            var attrName = input.attributes[j].name;
            if (attrName !== 'type' && attrName !== 'value') {
              input.removeAttribute(attrName);
            }
          }
        }
        for (var attr in params.inputAttributes) {
          input.setAttribute(attr, params.inputAttributes[attr]);
        }
      }

      // set class
      inputContainer.className = inputClass;
      if (params.inputClass) {
        addClass(inputContainer, params.inputClass);
      }

      hide(inputContainer);
    }

    var populateInputOptions = void 0;

    (function () {
      switch (params.input) {
        case 'text':
        case 'email':
        case 'password':
        case 'number':
        case 'tel':
          input = getChildByClass(modal, swalClasses.input);
          input.value = params.inputValue;
          input.placeholder = params.inputPlaceholder;
          input.type = params.input;
          show(input);
          break;
        case 'file':
          input = getChildByClass(modal, swalClasses.file);
          input.placeholder = params.inputPlaceholder;
          input.type = params.input;
          show(input);
          break;
        case 'range':
          var range = getChildByClass(modal, swalClasses.range);
          var rangeInput = range.querySelector('input');
          var rangeOutput = range.querySelector('output');
          rangeInput.value = params.inputValue;
          rangeInput.type = params.input;
          rangeOutput.value = params.inputValue;
          show(range);
          break;
        case 'select':
          var select = getChildByClass(modal, swalClasses.select);
          select.innerHTML = '';
          if (params.inputPlaceholder) {
            var placeholder = document.createElement('option');
            placeholder.innerHTML = params.inputPlaceholder;
            placeholder.value = '';
            placeholder.disabled = true;
            placeholder.selected = true;
            select.appendChild(placeholder);
          }
          populateInputOptions = function populateInputOptions(inputOptions) {
            for (var optionValue in inputOptions) {
              var option = document.createElement('option');
              option.value = optionValue;
              option.innerHTML = inputOptions[optionValue];
              if (params.inputValue === optionValue) {
                option.selected = true;
              }
              select.appendChild(option);
            }
            show(select);
            select.focus();
          };
          break;
        case 'radio':
          var radio = getChildByClass(modal, swalClasses.radio);
          radio.innerHTML = '';
          populateInputOptions = function populateInputOptions(inputOptions) {
            for (var radioValue in inputOptions) {
              var radioInput = document.createElement('input');
              var radioLabel = document.createElement('label');
              var radioLabelSpan = document.createElement('span');
              radioInput.type = 'radio';
              radioInput.name = swalClasses.radio;
              radioInput.value = radioValue;
              if (params.inputValue === radioValue) {
                radioInput.checked = true;
              }
              radioLabelSpan.innerHTML = inputOptions[radioValue];
              radioLabel.appendChild(radioInput);
              radioLabel.appendChild(radioLabelSpan);
              radioLabel.for = radioInput.id;
              radio.appendChild(radioLabel);
            }
            show(radio);
            var radios = radio.querySelectorAll('input');
            if (radios.length) {
              radios[0].focus();
            }
          };
          break;
        case 'checkbox':
          var checkbox = getChildByClass(modal, swalClasses.checkbox);
          var checkboxInput = getInput('checkbox');
          checkboxInput.type = 'checkbox';
          checkboxInput.value = 1;
          checkboxInput.id = swalClasses.checkbox;
          checkboxInput.checked = Boolean(params.inputValue);
          var label = checkbox.getElementsByTagName('span');
          if (label.length) {
            checkbox.removeChild(label[0]);
          }
          label = document.createElement('span');
          label.innerHTML = params.inputPlaceholder;
          checkbox.appendChild(label);
          show(checkbox);
          break;
        case 'textarea':
          var textarea = getChildByClass(modal, swalClasses.textarea);
          textarea.value = params.inputValue;
          textarea.placeholder = params.inputPlaceholder;
          show(textarea);
          break;
        case null:
          break;
        default:
          console.error('SweetAlert2: Unexpected type of input! Expected "text", "email", "password", "select", "checkbox", "textarea" or "file", got "' + params.input + '"');
          break;
      }
    })();

    if (params.input === 'select' || params.input === 'radio') {
      if (params.inputOptions instanceof Promise) {
        sweetAlert.showLoading();
        params.inputOptions.then(function (inputOptions) {
          sweetAlert.hideLoading();
          populateInputOptions(inputOptions);
        });
      } else if (_typeof(params.inputOptions) === 'object') {
        populateInputOptions(params.inputOptions);
      } else {
        console.error('SweetAlert2: Unexpected type of inputOptions! Expected object or Promise, got ' + _typeof(params.inputOptions));
      }
    }

    openModal(params.animation, params.onOpen);

    // Focus the first element (input or button)
    if (params.allowEnterKey) {
      setFocus(-1, 1);
    } else {
      if (document.activeElement) {
        document.activeElement.blur();
      }
    }

    // fix scroll
    getContainer().scrollTop = 0;

    // Observe changes inside the modal and adjust height
    if (typeof MutationObserver !== 'undefined' && !swal2Observer) {
      swal2Observer = new MutationObserver(sweetAlert.recalculateHeight);
      swal2Observer.observe(modal, { childList: true, characterData: true, subtree: true });
    }
  });
};

/*
 * Global function to determine if swal2 modal is shown
 */
sweetAlert.isVisible = function () {
  return !!getModal();
};

/*
 * Global function for chaining sweetAlert modals
 */
sweetAlert.queue = function (steps) {
  queue = steps;
  var resetQueue = function resetQueue() {
    queue = [];
    document.body.removeAttribute('data-swal2-queue-step');
  };
  var queueResult = [];
  return new Promise(function (resolve, reject) {
    (function step(i, callback) {
      if (i < queue.length) {
        document.body.setAttribute('data-swal2-queue-step', i);

        sweetAlert(queue[i]).then(function (result) {
          queueResult.push(result);
          step(i + 1, callback);
        }, function (dismiss) {
          resetQueue();
          reject(dismiss);
        });
      } else {
        resetQueue();
        resolve(queueResult);
      }
    })(0);
  });
};

/*
 * Global function for getting the index of current modal in queue
 */
sweetAlert.getQueueStep = function () {
  return document.body.getAttribute('data-swal2-queue-step');
};

/*
 * Global function for inserting a modal to the queue
 */
sweetAlert.insertQueueStep = function (step, index) {
  if (index && index < queue.length) {
    return queue.splice(index, 0, step);
  }
  return queue.push(step);
};

/*
 * Global function for deleting a modal from the queue
 */
sweetAlert.deleteQueueStep = function (index) {
  if (typeof queue[index] !== 'undefined') {
    queue.splice(index, 1);
  }
};

/*
 * Global function to close sweetAlert
 */
sweetAlert.close = sweetAlert.closeModal = function (onComplete) {
  var container = getContainer();
  var modal = getModal();
  if (!modal) {
    return;
  }
  removeClass(modal, swalClasses.show);
  addClass(modal, swalClasses.hide);
  clearTimeout(modal.timeout);

  resetPrevState();

  var removeModalAndResetState = function removeModalAndResetState() {
    container.parentNode.removeChild(container);
    removeClass(document.documentElement, swalClasses.shown);
    removeClass(document.body, swalClasses.shown);
    undoScrollbar();
    undoIOSfix();
  };

  // If animation is supported, animate
  if (animationEndEvent && !hasClass(modal, swalClasses.noanimation)) {
    modal.addEventListener(animationEndEvent, function swalCloseEventFinished() {
      modal.removeEventListener(animationEndEvent, swalCloseEventFinished);
      if (hasClass(modal, swalClasses.hide)) {
        removeModalAndResetState();
      }
    });
  } else {
    // Otherwise, remove immediately
    removeModalAndResetState();
  }
  if (onComplete !== null && typeof onComplete === 'function') {
    setTimeout(function () {
      onComplete(modal);
    });
  }
};

/*
 * Global function to click 'Confirm' button
 */
sweetAlert.clickConfirm = function () {
  return getConfirmButton().click();
};

/*
 * Global function to click 'Cancel' button
 */
sweetAlert.clickCancel = function () {
  return getCancelButton().click();
};

/**
 * Set default params for each popup
 * @param {Object} userParams
 */
sweetAlert.setDefaults = function (userParams) {
  if (!userParams || (typeof userParams === 'undefined' ? 'undefined' : _typeof(userParams)) !== 'object') {
    return console.error('SweetAlert2: the argument for setDefaults() is required and has to be a object');
  }

  for (var param in userParams) {
    if (!defaultParams.hasOwnProperty(param) && param !== 'extraParams') {
      console.warn('SweetAlert2: Unknown parameter "' + param + '"');
      delete userParams[param];
    }
  }

  _extends(modalParams, userParams);
};

/**
 * Reset default params for each popup
 */
sweetAlert.resetDefaults = function () {
  modalParams = _extends({}, defaultParams);
};

sweetAlert.noop = function () {};

sweetAlert.version = '6.4.2';

sweetAlert.default = sweetAlert;

return sweetAlert;

})));
if (window.Sweetalert2) window.sweetAlert = window.swal = window.Sweetalert2;

/*
* Ksijs JavaScript Addon
* Config
* 
* @版本:v1.0.0
* @更新日期:
* @說明:
*       自訂義套件參數檔
*       
*/

'use strict';

var myConfig = {
    //範例:
    //是否在欄位按下Enter時，跳至下一欄位 true false
    //common_isInputEnterToNext: true,

    //日期選擇器西元年西元值日期格式
    //common_datepickerDateFormat: 'yy-mm-dd',

    //日期選擇器民國年西元值日期格式
    //common_datepickerTwAdDateFormat: 'yy-mm-dd',

    //日期選擇器民國年民國值日期格式
    //common_datepickerTwROCDateFormat: 'yy-mm-dd'
}


/*
* Ksijs JavaScript Addon
* Number
* 
* @版本:v1.0.0
* @更新日期:
* @說明:
*       因為在Javascript浮點數運算上會有誤差值
*       需經過處裡以得到較精確數值
*       這裡擴充Number方法
*       Number.add(arg) Number.sub(arg) Number.mul(arg) Number.div(arg)
*/

//除法函數，用來得到精確的除法結果
//說明：javascript的除法結果會有誤差，在兩個浮點數相除的時候會比較明顯。這個函數返回較為精確的除法結果。
//調用：accDiv(arg1,arg2)
//返回值：arg1除以arg2的精確結果
'use strict';

function accDiv(arg1, arg2) {
    var t1 = 0, t2 = 0, r1, r2;
    try {
        t1 = arg1.toString().split(".")[1].length
    } catch (e) {
    }
    try {
        t2 = arg2.toString().split(".")[1].length
    } catch (e) {
    }
    r1 = Number(arg1.toString().replace(".", ""));
    r2 = Number(arg2.toString().replace(".", ""));
    return (r1 / r2) * Math.pow(10, t2 - t1);
}

//給Number類型增加一個div方法，調用起來更加方便。
Number.prototype.div = function (arg) {
    return accDiv(this, arg);
};

//乘法函數，用來得到精確的乘法結果
//說明：javascript的乘法結果會有誤差，在兩個浮點數相乘的時候會比較明顯。這個函數返回較為精確的乘法結果。
//調用：accMul(arg1,arg2)
//返回值：arg1乘以arg2的精確結果
function accMul(arg1, arg2) {
    var m = 0, s1 = arg1.toString(), s2 = arg2.toString();
    try {
        m += s1.split(".")[1].length
    } catch (e) {
    }
    try {
        m += s2.split(".")[1].length
    } catch (e) {
    }
    return Number(s1.replace(".", "")) * Number(s2.replace(".", "")) / Math.pow(10, m);
}

//給Number類型增加一個mul方法，調用起來更加方便。
Number.prototype.mul = function (arg) {
    return accMul(arg, this);
};

//加法函數，用來得到精確的加法結果
//說明：javascript的加法結果會有誤差，在兩個浮點數相加的時候會比較明顯。這個函數返回較為精確的加法結果。
//調用：accAdd(arg1,arg2)
//返回值：arg1加上arg2的精確結果
function accAdd(arg1, arg2) {
    var r1, r2, m;
    try {
        r1 = arg1.toString().split(".")[1].length
    } catch (e) {
        r1 = 0
    }
    try {
        r2 = arg2.toString().split(".")[1].length
    } catch (e) {
        r2 = 0
    }
    m = Math.pow(10, Math.max(r1, r2));
    return (arg1 * m + arg2 * m) / m;
}
//給Number類型增加一個add方法，調用起來更加方便。
Number.prototype.add = function (arg) {
    return accAdd(arg, this);
};

//減法函數
function accSub(arg1, arg2) {
    var r1, r2, m, n;
    try {
        r1 = arg1.toString().split(".")[1].length
    } catch (e) {
        r1 = 0
    }
    try {
        r2 = arg2.toString().split(".")[1].length
    } catch (e) {
        r2 = 0
    }
    m = Math.pow(10, Math.max(r1, r2));
    //last modify by deeka
    //動態控制精度長度
    n = (r1 >= r2) ? r1 : r2;
    return ((arg2 * m - arg1 * m) / m).toFixed(n);
}

///給number類增加一個sub方法，調用起來更加方便
Number.prototype.sub = function (arg) {
    return accSub(arg, this);
};

//取得小數位數
Number.prototype.countDecimals = function () {
    if (Math.floor(this.valueOf()) === this.valueOf()) return 0;
    return this.toString().split(".")[1].length || 0;
}
/*
* Ksijs JavaScript Addon
* Date
* 
* @版本:v1.0.0
* @更新日期:
* @說明:
*       因為JSON有時區問題,故欄位給值，請放入字串，例
*       a_arg.newRow['PARA_DATE3'] = myDate.now.date.toString(); 
*       http://jsfiddle.net/laienyan/jLzWY/8/
*
*/

'use strict';

var myDate = new Object();

//將日期轉為不含時間字串2014/06/26
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.dateToStr(l_dt);
myDate.dateToStr = function (a_date) {
    var l_yy = a_date.getFullYear();
    var l_mm = a_date.getMonth() + 1; //Months are zero based
    var l_dd = a_date.getDate();
    return l_yy + "/" + (l_mm <= 9 ? '0' + l_mm : l_mm) + "/" + (l_dd <= 9 ? '0' + l_dd : l_dd);
}

//將日期轉為字串2014/06/26 18:23:23
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.dateTimeToStr(l_dt);
myDate.dateTimeToStr = function (a_date) {
    var l_hh = a_date.getHours();
    var l_nn = a_date.getMinutes();
    var l_ss = a_date.getSeconds();
    return myDate.dateToStr(a_date) + ' ' + (l_hh <= 9 ? '0' + l_hh : l_hh) + ":" + (l_nn <= 9 ? '0' + l_nn : l_nn) + ":" + (l_ss <= 9 ? '0' + l_ss : l_ss);
}


//將日期轉為不含時間字串104/06/26
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.dateToStrTW(l_dt);
myDate.dateToStrTW = function (a_date) {
    var l_yy = a_date.getFullYear()-1911;
    var l_mm = a_date.getMonth() + 1; //Months are zero based
    var l_dd = a_date.getDate();
    return l_yy + "/" + (l_mm <= 9 ? '0' + l_mm : l_mm) + "/" + (l_dd <= 9 ? '0' + l_dd : l_dd);
}

//將日期轉為字串104/06/26 18:23:23
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.dateTimeToStrTW(l_dt);
myDate.dateTimeToStrTW = function (a_date) {
    var l_hh = a_date.getHours();
    var l_nn = a_date.getMinutes();
    var l_ss = a_date.getSeconds();
    return myDate.dateToStrTW(a_date) + ' ' + (l_hh <= 9 ? '0' + l_hh : l_hh) + ":" + (l_nn <= 9 ? '0' + l_nn : l_nn) + ":" + (l_ss <= 9 ? '0' + l_ss : l_ss);
}

//將日期轉為不含時間字串1040626
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.dateToStrTW7(l_dt);
myDate.dateToStrTW7 = function (a_date) {
    var l_yy = a_date.getFullYear() - 1911;
    var l_mm = a_date.getMonth() + 1; //Months are zero based
    var l_dd = a_date.getDate();
    return l_yy + "" + (l_mm <= 9 ? '0' + l_mm : l_mm) + "" + (l_dd <= 9 ? '0' + l_dd : l_dd);
}


//取得目前日期含時間
//例用範例：var l_dt = myDate.now();
myDate.now = function () {
    var l_d = new Date();
    return l_d;
}

//取得目前日期不含時間
//例用範例：var l_dt = myDate.now.date();
myDate.now.date = function () {
    var l_d = new Date();
    l_d.setHours(0);
    l_d.setMinutes(0);
    l_d.setSeconds(0);
    l_d.setMilliseconds(0);
    return l_d;
}

//取得目前民國7碼日期yyyymmdd
//例用範例：var l_dt = myDate.now.dateTW();
myDate.now.dateTW = function () {
    var a_date = new Date();
    var l_yy = a_date.getFullYear() - 1911;
    var l_mm = a_date.getMonth() + 1; //Months are zero based
    var l_dd = a_date.getDate();
    return l_yy + "" + (l_mm <= 9 ? '0' + l_mm : l_mm) + "" + (l_dd <= 9 ? '0' + l_dd : l_dd);
}

//取得目前民國14碼日期時間yyyymmdd hhMMss
//例用範例：var l_dt = myDate.now.datetimeTW();
myDate.now.datetimeTW = function () {
    var a_date = new Date();
    var l_yy = a_date.getFullYear() - 1911;
    var l_mm = a_date.getMonth() + 1; //Months are zero based
    var l_dd = a_date.getDate();

    var l_hh = a_date.getHours();
    var l_nn = a_date.getMinutes();
    var l_ss = a_date.getSeconds();
    return l_yy + "" + (l_mm <= 9 ? '0' + l_mm : l_mm) + "" + (l_dd <= 9 ? '0' + l_dd : l_dd)+' '+ (l_hh <= 9 ? '0' + l_hh : l_hh) + "" + (l_nn <= 9 ? '0' + l_nn : l_nn) + "" + (l_ss <= 9 ? '0' + l_ss : l_ss);
}

//取得傳入日期不含時間
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.now.date(l_dt);
myDate.date = function (a_d) {
    var l_d = new Date(a_d);
    l_d.setHours(0);
    l_d.setMinutes(0);
    l_d.setSeconds(0);
    l_d.setMilliseconds(0);
    return l_d.get;
}

//取得特定日期加減天數
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.addDays(l_dt,2);
myDate.addDays = function (a_d, a_days) {
    var l_d = new Date(a_d);
    l_d.setDate(a_d.getDate() + a_days);
    return l_d;
}

//取得特定日期加減月數
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.addMonths(l_dt,2);
myDate.addMonths = function (a_d, a_months) {
    var l_d = new Date(a_d);
    var l_date = l_d.getDate();

    l_d.setDate(1);
    l_d.setMonth(l_d.getMonth() + a_months);
    l_d.setDate(Math.min(l_date, myDate.getDaysInMonth(l_d)));
    return l_d;
}

//取得特定日期加減年份
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.addYears(l_dt,2);
myDate.addYears = function (a_d, a_years) {
    var l_d = new Date(a_d);
    l_d.setYear(a_d.getFullYear() + a_years);
    return l_d;
}


//取得特定日期當年的1月1號
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.fistDayOfYear(l_dt);
myDate.fistDayOfYear = function (a_d) {
    var l_d = new Date(a_d);
    l_d.setMonth(0, 1); //1月的1號
    l_d.setHours(0);
    l_d.setMinutes(0);
    l_d.setSeconds(0);
    l_d.setMilliseconds(0);
    return l_d;
}

//取得特定日期當年的最後一天(例︰12/31號)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.lastDayOfYear(l_dt);
myDate.lastDayOfYear = function (a_d) {
    var l_d = new Date(a_d);
    l_d.setMonth(11, 31); //12月的31號
    l_d.setHours(0);
    l_d.setMinutes(0);
    l_d.setSeconds(0);
    l_d.setMilliseconds(0);
    return l_d;
}


//取得特定日期當月的1號
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.fistDayOfMonth(l_dt);
myDate.fistDayOfMonth = function (a_d) {
    var l_d = new Date(a_d);
    l_d.setDate(1); //當月的1號
    l_d.setHours(0);
    l_d.setMinutes(0);
    l_d.setSeconds(0);
    l_d.setMilliseconds(0);
    return l_d;
}


//取得特定日期當月的最後一天(例︰31號)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.lastDayOfMonth(l_dt);
myDate.lastDayOfMonth = function (a_d) {
    var l_d = myDate.addMonths(myDate.fistDayOfMonth(a_d), 1);
    var l_d2 = myDate.addDays(l_d, -1);
    return l_d2;
}


//取得目前日期含時間(回傳字串)
//例用範例：var l_dt = myDate.now.toString();
myDate.now.toString = function () {
    return myDate.dateTimeToStr(myDate.now());
}

//取得目前日期不含時間(回傳字串)
//例用範例：var l_dt = myDate.now.date.toString();
myDate.now.date.toString = function () {
    return myDate.dateToStr(myDate.now.date());
}



//取得傳入日期不含時間(回傳字串)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.now.date.toString(l_dt);
myDate.date.toString = function (a_d) {
    return myDate.dateToStr(myDate.date(a_d));
}

//取得特定日期加減天數(回傳字串)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.addDays.toString(l_dt,2);
myDate.addDays.toString = function (a_d, a_days) {
    return myDate.dateTimeToStr(myDate.addDays(a_d, a_days));
}

//取得特定日期加減月數(回傳字串)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.addMonths.toString(l_dt,2);
myDate.addMonths.toString = function (a_d, a_months) {
    return myDate.dateTimeToStr(myDate.addMonths(a_d, a_months));
}

//取得特定日期加減年份(回傳字串)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.addYears.toString(l_dt,2);
myDate.addYears.toString = function (a_d, a_years) {
    return myDate.dateTimeToStr(myDate.addYears(a_d, a_years));
}


//取得特定日期當年的1月1號(回傳字串)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.fistDayOfYear.toString(l_dt);
myDate.fistDayOfYear.toString = function (a_d) {
    return myDate.dateTimeToStr(myDate.fistDayOfYear(a_d));
}

//取得特定日期當年的最後一天(例︰12/31號)(回傳字串)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.lastDayOfYear.toString(l_dt);
myDate.lastDayOfYear.toString = function (a_d) {
    return myDate.dateTimeToStr(myDate.lastDayOfYear(a_d));
}


//取得特定日期當月的1號(回傳字串)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.fistDayOfMonth.toString(l_dt);
myDate.fistDayOfMonth.toString = function (a_d) {
    return myDate.dateTimeToStr(myDate.fistDayOfMonth(a_d));
}


//取得特定日期當月的最後一天(例︰31號)(回傳字串)
//例用範例：var l_dt = new Date(); var l_dt2 = myDate.lastDayOfMonth.toString(l_dt);
myDate.lastDayOfMonth.toString = function (a_d) {
    return myDate.dateTimeToStr(myDate.lastDayOfMonth(a_d));
}

//將字串轉為日期
myDate.strToDate = function (a_str)
{
    if (a_str instanceof Date)
        return myDate.date(a_str);
    else
    {
        var l_d = new Date(a_str);
        return myDate.date(l_d);
    }
}

//將字串轉為日期字串yyyy/mm/dd
myDate.strToDateStr = function (a_str) {
    if (a_str instanceof Date)
        return myDate.date.toString(a_str);
    else {
        var l_d = new Date(a_str);
        return myDate.date.toString(l_d);
    }
}

//是否為閏年
myDate.isLeapYear = function (a_d) {
    var l_d = new Date(a_d);
    var l_year = l_d.getFullYear();

    return (((l_year % 4 === 0) && (l_year % 100 !== 0)) || (l_year % 400 === 0));
}

//取得當月總天數
myDate.getDaysInMonth = function (a_d) {
    var l_d = new Date(a_d);
    var l_year = l_d.getFullYear();
    var l_month = l_d.getMonth();

    return [31, (myDate.isLeapYear(l_d) ? 29 : 28), 31, 30, 31, 30, 31, 31, 30, 31, 30, 31][l_month];
}
/*
* Ksijs JavaScript Addon
* Common
* 
* @版本:v1.0.0
* @更新日期:
* @說明:
*       共用的JS方法
*       
*/
'use strict';

//擴充String format 
//'{0}{1}'.format('test1','test2'); => 'test1test2'
String.prototype.format = String.prototype.f = function () {
    var s = this,
        i = arguments.length;
    while (i--) {
        s = s.replace(new RegExp('\\{' + i + '\\}', 'gm'), arguments[i]);
    }
    return s;
};


//參數設定產生器
var ksiConfigGenerate = function (obj) {
    var config = {};
    config._default = {
        //是否在欄位按下Enter時，跳至下一欄位 true false
        common_isInputEnterToNext: true,

        //日期選擇器西元年西元值日期格式
        common_datepickerDateFormat: 'yy/mm/dd',

        //日期選擇器民國年西元值日期格式
        common_datepickerTwAdDateFormat: 'yy/mm/dd',

        //日期選擇器民國年民國值日期格式
        common_datepickerTwROCDateFormat: 'yy/mm/dd'
    };

    config.config = {};

    if (typeof obj !== 'object') {
        throw ksijsLocalized.common.configIsNotObjectMsg;
    } else {
        config.config = obj;
    };

    config.getValue = function (key) {
        return typeof config.config[key] === 'undefined' ? config._default[key] : config.config[key];
    }

    config.getDefaultValue = function (key) {
        return config._default[key];
    }

    config.addConfig = function (addObj) {
        if (typeof addObj !== 'object') {
            throw ksijsLocalized.common.configIsNotObjectMsg;
        } else {
            for (var o in addObj) {
                config.config[o] = addObj[o];
            }
        };
    }

    return config;
}

//載入設定檔
var ksiConfig = ksiConfigGenerate(myConfig);


var copyRow = function (a_obj) {
    if (a_obj == null || typeof (a_obj) != 'object')
        return a_obj;
    var l_temp = a_obj.constructor();
    for (var l_key in a_obj)
        l_temp[l_key] = copyRow(a_obj[l_key]);
    return l_temp;
}

//copy row with execlude
//排除某些欄位不copy
//a_exec = 'col1;col2;col3'
var copyRowWithExec = function (a_obj, a_exec) {
    if (a_obj == null || typeof (a_obj) != 'object')
        return a_obj;
    var l_temp = a_obj.constructor();
    for (var l_key in a_obj)
    {
        if (!isInArrayStr(l_key, a_exec))
          l_temp[l_key] = copyRowWithExec(a_obj[l_key]);
    }
    return l_temp;
}

//copy Value with execlude
//排除某些欄位不copy
//a_exec = array of string ['col1','col2','col3']
var copyValueWithExec = function (a_dstObj, a_srcObj, a_exec) {
    if (a_dstObj == null || typeof (a_dstObj) != 'object')
        return;
    if (a_srcObj == null || typeof (a_srcObj) != 'object')
        return;
    for (var l_key in a_srcObj) {
        if (!isInArray(l_key, a_exec))
            a_dstObj[l_key] = a_srcObj[l_key];
    }
}

var newRow = function (a_obj) {
    if (a_obj == null || typeof (a_obj) != 'object')
        return a_obj;
    var l_temp = a_obj.constructor();
    for (var l_key in a_obj)
        l_temp[l_key] = null;
    return l_temp;
}

//判斷字串是否在陣列中
//a_srcFieldsArr 為陣列
var isInArray = function (a_str, a_srcFieldsArr) {
    if (a_str == null) return false;
    if (a_srcFieldsArr == null) return false;
    for (var l_str in a_srcFieldsArr) {
        if (a_srcFieldsArr[l_str].toUpperCase() == a_str.toUpperCase())
            return true;
    }
    return false;
}

//判斷字串是否在以;為分格的字串（陣列）中
//a_srcFields 為字串; 例:'abcd;23;23'
var isInArrayStr = function (a_str, a_srcFields) {
    if (a_srcFields == null) return false;
    if (a_srcFields == '') return false;
    var l_arr = a_srcFields.toString().split(";");
    for (var l_str in l_arr) {
        if (l_arr[l_str].toUpperCase() == a_str.toUpperCase())
            return true;
    }
    return false;
}

var padLeft = function (str, lenght) {
    if (str.length >= lenght)
        return str;
    else
        return padLeft("0" + str, lenght);
}

var padRight = function (str, lenght) {
    if (str.length >= lenght)
        return str;
    else
        return padRight(str + "0", lenght);
}

var newDeltaRow = function ()
{ var l_dr = new Object(); l_dr.oldRow = null; l_dr.newRow = null; return l_dr; }


var newDeltaDetail = function ()
{ var l_d = new Object(); l_d.id = ''; l_d.rows = []; return l_d; }

var newDeltaMD = function ()
{ var l_d = new Object(); l_d.searchData = null; l_d.prog_No = nvl(window._Prog_No, ''); l_d.prog_Id = nvl(window._Prog_Id, ''); l_d.userId = ""; l_d.type = ""; l_d.masterRow = newDeltaRow(); l_d.masterRows = []; l_d.details = []; return l_d; }

var newDeltaQuOther = function ()
{ var l_d = new Object(); l_d.name = ''; l_d.oldRow = new Object(); return l_d; }


//使用RowId來找到資料在Row Array中的位置
var getRowByField = function (a_Field, a_Value, a_srcRows) {
    if ((a_srcRows == null) || (a_srcRows.length == 0)) return null;
    if (typeof (a_srcRows[0][a_Field]) == "undefined") {
        var msg = ksijsLocalized.common.getRowByFieldMsg.format(a_Field, a_srcRows.toString());
        swal(msg, '', 'warning').catch(swal.noop);
        return null;
    }
    var i = -1;
    for (var l_row in a_srcRows) {
        i++;
        if (a_srcRows[l_row][a_Field] == a_Value)
            return a_srcRows[l_row];
    }
    return null;
}

//使用RowId來找到資料在Row Array中的位置
var indexOfRowId = function (a_rowId, a_srcRows) {
    if ((a_srcRows == null) || (a_srcRows.length == 0)) return -1;
    if (typeof (a_srcRows[0]["ROWSEQ"]) == "undefined") {
        var msg = ksijsLocalized.common.indexOfRowIdMsg.format(a_srcRows.toString());
        swal(msg, '', 'warning').catch(swal.noop);
        return -1;
    }
    var i = -1;
    for (var l_row in a_srcRows) {
        i++;
        if (a_srcRows[l_row]["ROWSEQ"] == a_rowId)
            return i;
    }
    return i;
}
//找到a_row在Row Array中的位置
var indexOfRow = function (a_row, a_srcRows) {
    if (a_row == null) return -1;
    var l_rowId = a_row["ROWSEQ"];
    if (l_rowId == null) return -1;
    return indexOfRowId(l_rowId, a_srcRows);
}

//找到鄰近（上一筆或下一筆）資料RowIndex, Index為-1表示找不到（for delete）
var getNearRowIndex = function (a_row, a_srcRows) {
    var l_pos = indexOfRow(a_row, a_srcRows)
    var l_priorPos = 0;
    //找不到目前這筆
    if (l_pos == -1)
        return -1;
        //目前這筆是第1筆
    else if (l_pos == 0) {
        //則回傳下一筆
        if (a_srcRows.length > 1)
            return 1;
        else return -1;
    }
    else {
        l_priorPos = l_pos - 1;
        return l_priorPos;
    }
}

//找到鄰近（上一筆或下一筆）資料（for delete）
var getNearRow = function (a_row, a_srcRows) {
    var l_priorRowIndex = getNearRowIndex(a_row, a_srcRows);
    if (l_priorRowIndex == -1) {
        return null;
    } else return a_srcRows[l_priorRowIndex];
}

//找到鄰近（上一筆或下一筆）資料（for delete）, 因為有排序問題，故加入RowMap
var getNearRowWithMap = function (a_row, a_srcRows, a_rowMap) {
    if (a_rowMap.length == 0) return null;
    //目前Row在實際Data中的index
    var l_pos = indexOfRow(a_row, a_srcRows);
    if (l_pos == -1) return null;
    var l_pos_map = 0;
    //用rowMap推算目前Row在View中的index
    l_pos_map = a_rowMap[l_pos];

    //最近一筆=在View中的index -1
    if (l_pos_map == 0)
      l_pos_map = 1;
    else if (l_pos_map > 0)
      l_pos_map--;
    var l_priorRowIndex = -1;
    //最近一筆在實際資料的index
    for (var i = 0; i < a_rowMap.length; i++) {
        if (a_rowMap[i] == l_pos_map)
        {
            l_priorRowIndex = i;
            break;
        }
    }
    if (l_priorRowIndex == -1) {
        return null;
    } else return a_srcRows[l_priorRowIndex];
}

//找到上一筆資料RowId, RowId為0表示找不到
var getNearRowId = function (a_row, a_srcRows) {
    var l_nearRow = getNearRow(a_row, a_srcRows);
    if (l_nearRow == null)
        return 0;
    else return l_nearRow["ROWSEQ"];
}


//找到上一筆資料RowId, RowId為0表示找不到, 因為有排序問題，故加入RowMap
var getNearRowIdWithMap = function (a_row, a_srcRows, a_rowMap) {
    var l_nearRow = getNearRowWithMap(a_row, a_srcRows, a_rowMap);
    if (l_nearRow == null)
        return 0;
    else return l_nearRow["ROWSEQ"];
}



//找到上一筆資料RowId, Index為-1表示找不到
var getPriorRowIndex = function (a_row, a_srcRows) {
    var l_pos = indexOfRow(a_row, a_srcRows)
    //找不到目前這筆
    if (l_pos == -1)
        return -1;
        //目前這筆是第1筆
    else if (l_pos == 0) {
        return -1; //則回傳第-1筆
    }
    else {
        return l_pos - 1;
    }
}

//找到下一筆資料RowId, Index為-1表示找不到
var getNextRowIndex = function (a_row, a_srcRows) {
    var l_pos = indexOfRow(a_row, a_srcRows)
    //找不到目前這筆
    if (l_pos == -1)
        return -1;
        //目前這筆是第end筆
    else if (l_pos == a_srcRows.length - 1) {
        return -1;  //則回傳第-1筆
    }
    else {
        return l_pos + 1;
    }
}

//找到Row Array中最大RowId
var getMaxRowId = function (a_srcRows) {
    if ((a_srcRows == null) || (a_srcRows.length == 0)) return 0;
    var i = 0;
    for (var l_row in a_srcRows) {
        if (typeof (a_srcRows[l_row]["ROWSEQ"]) == "undefined") {
            var msg = ksijsLocalized.common.getMaxRowIdUdfMsg.format(a_srcRows[l_row].toString());
            swal(msg, '', 'warning').catch(swal.noop);
            return -1;
        }
        if (a_srcRows[l_row]["ROWSEQ"] == null) {
            var msg = ksijsLocalized.common.getMaxRowIdNullMsg.format(a_srcRows[l_row].toString());
            swal(msg, '', 'warning').catch(swal.noop);
            return -1;
        }
        if (a_srcRows[l_row]["ROWSEQ"] > i)
            i = a_srcRows[l_row]["ROWSEQ"];
    }
    return i;
}

//設定Insert資料的RowId
var setNewRowId = function (a_row, a_srcRows) {
    if (a_row == null) {
        var msg = ksijsLocalized.common.setNewRowIdMsg1.format(a_row.toString());
        swal(msg, '', 'warning').catch(swal.noop);
        return false;
    }
    if (a_srcRows == null) {
        var msg = ksijsLocalized.common.setNewRowIdMsg2.format(a_srcRows.toString());
        swal(msg, '', 'warning').catch(swal.noop);
        return false;
    }
    var l_max = getMaxRowId(a_srcRows);
    if (l_max == -1) return false;
    a_row["ROWSEQ"] = l_max + 1;
    return true;
}


/*
ng-Grid DoubleClick row plugin
*/
function ngGridDoubleClick() {
    var self = this;
    self.$scope = null;
    self.myGrid = null;

    // The init method gets called during the ng-grid directive execution.
    self.init = function (scope, grid, services) {
        // The directive passes in the grid scope and the grid object which
        // we will want to save for manipulation later.
        self.$scope = scope;
        self.myGrid = grid;
        // In this example we want to assign grid events.
        self.assignEvents();
    };
    self.assignEvents = function () {
        // Here we set the double-click event handler to the header container.
        if (isMobileCheck()) {
            var touchtime = 0;
            var lastObject = null;
            self.myGrid.$canvas.on("click", function (event) {
                if (touchtime == 0) {
                    // set first click
                    touchtime = new Date().getTime();
                    lastObject = self.$scope.selectedItems[0];
                } else {
                    // compare first click to this click and see if they occurred within double click threshold
                    if (((new Date().getTime()) - touchtime) < 400) {
                        // double click occurred
                        if (self.$scope.selectedItems[0] === lastObject) {
                            self.onDoubleClick(event);
                        }
                        touchtime = 0;
                        lastObject = null;
                    } else {
                        // not a double click so set as a new first click
                        touchtime = new Date().getTime();
                        lastObject = self.$scope.selectedItems[0];
                    }
                }
            });
        } else {
            self.myGrid.$canvas.on('dblclick', self.onDoubleClick);
        }
    };
    // double-click function
    self.onDoubleClick = function (event) {
        self.myGrid.config.dblClickFn(self.$scope.selectedItems[0],event);
        self.$scope.$apply();

    };
}


//回傳貨幣格式.
//argValue檢查值.
function AdjMoneyFormat(argValue) {
    var isMinus = false;
    var tempValue = argValue;
    var decimalValue = "";
    var dotValue = "";
    var dotIndex;
    var splitValue;
    var finalValue = "";
    var shiftIndex;
    //先檢查是否有輸入負數.
    if (argValue.indexOf("-", 0) == 0) {
        isMinus = true;
    }
    //把value中的逗號、負號取代掉 重新格式化.
    tempValue = ReplaceAll(tempValue, "-", "");
    tempValue = ReplaceAll(tempValue, ",", "");
    //若開頭文字有輸入0 則把0刪除.
    while (tempValue.substring(0, 1) == '0' && tempValue.length != 1) {
        tempValue = tempValue.substring(1, tempValue.length);
    }
    //alert(argValue + " to " + tempValue);
    //取出小數位數位置.
    dotIndex = tempValue.indexOf(".", 0);
    //把整數和小數位數拆開.
    if (dotIndex != -1) {
        decimalValue = tempValue.substring(0, dotIndex);
    }
    else {
        decimalValue = tempValue;
    }
    if (dotIndex != -1) {
        dotValue = tempValue.substring(dotIndex + 1);
        //把多的點取代掉.
        dotValue = ReplaceAll(dotValue, ".", "");
    }
    //alert(argValue + " to [" + decimalValue + "][" + dotValue + "]");
    //把整數串分割開.
    splitValue = decimalValue.split("");
    //alert(finalValue);
    //加上三位一撇.
    shiftIndex = splitValue.length % 3;
    //alert(shiftIndex);
    for (var i = 0; i < splitValue.length; i++) {
        if (i % 3 == shiftIndex && i != 0) {
            finalValue = finalValue + ",";
        }
        finalValue = finalValue + splitValue[i];
    }
    if (dotValue != "") {
        finalValue = finalValue + "." + dotValue;
    }
    if (isMinus) {
        return "-" + finalValue;
    }
    else {
        return finalValue;
    }
}


//argValue檢查值.
function rowMapReverse(a_rowMap, a_value) {
    var l_index = 0;
    for (var i = 0; i < a_rowMap.length; i++) {
        if (a_rowMap[i] == a_value) {
            l_index = i;
            break;
        }
    }
    return l_index;
}


function dateToStr(a_date) {
    var l_yy = a_date.getFullYear();
    var l_mm = a_date.getMonth() + 1; //Months are zero based
    var l_dd = a_date.getDate();
    return l_yy + "/" + (l_mm <= 9 ? '0' + l_mm : l_mm) + "/" + (l_dd <= 9 ? '0' + l_dd : l_dd);
}

function dateTimeToStr(a_date) {
    var l_hh = a_date.getHours();
    var l_nn = a_date.getMinutes();
    var l_ss = a_date.getSeconds();
    return dateToStr(a_date) + ' ' + (l_hh <= 9 ? '0' + l_hh : l_hh) + ":" + (l_nn <= 9 ? '0' + l_nn : l_nn) + ":" + (l_ss <= 9 ? '0' + l_ss : l_ss);
}

function datepickerIni() {
    

    $(document).on('focus', '.datepicker', function () {
        $(this).datepicker({
            dateFormat: ksiConfig.getValue("common_datepickerDateFormat"),
            changeYear: true,
            regional: "zh-TW",
            beforeShow: function (input, inst) {
                if ($(this).attr('maxDate')) {
                    //var dateItem = $('#' + $(this).attr('maxDate'));
                    //if (dateItem.val() !== "") {
                    //    $(this).datepicker('option', 'maxDate', dateItem.val());
                    //}
                    $(this).datepicker('option', 'maxDate', $(this).attr('maxDate'));
                }

                if ($(this).attr('minDate')) {
                    //var dateItem = $('#' + $(this).attr('minDate'));
                    //if (dateItem.val() !== "") {
                    //    $(this).datepicker('option', 'minDate', dateItem.val());
                    //}
                    $(this).datepicker('option', 'minDate', $(this).attr('minDate'));
                }
            }
        });
    });

    $(document).on('focus', '.datepicker-tw-ad', function () {
        $(this).datepicker({
            dateFormat: ksiConfig.getValue("common_datepickerTwAdDateFormat"),
            changeYear: true,
            regional: "zh-TW-AD",
            beforeShow: function (input, inst) {
                if ($(this).attr('maxDate')) {
                    var dateItem = $('#' + $(this).attr('maxDate'));
                    if (dateItem.val() !== "") {
                        $(this).datepicker('option', 'maxDate', dateItem.val());
                    }
                }

                if ($(this).attr('minDate')) {
                    var dateItem = $('#' + $(this).attr('minDate'));
                    if (dateItem.val() !== "") {
                        $(this).datepicker('option', 'minDate', dateItem.val());
                    }
                }
            }
        });
    });

    $(document).on('focus', '.datepicker-tw-roc', function () {
        $(this).datepicker({
            dateFormat: ksiConfig.getValue("common_datepickerTwROCDateFormat"),
            changeYear: true,
            regional: "zh-TW-ROC",
            beforeShow: function (input, inst) {
                if ($(this).attr('maxDate')) {
                    var dateItem = $('#' + $(this).attr('maxDate'));
                    if (dateItem.val() !== "") {
                        $(this).datepicker('option', 'maxDate', dateItem.val());
                    }

                }

                if ($(this).attr('minDate')) {
                    var dateItem = $('#' + $(this).attr('minDate'));
                    if (dateItem.val() !== "") {
                        $(this).datepicker('option', 'minDate', dateItem.val());
                    }
                }

            }
        });
    });

}

function datetimepickerIni() {

    $(document).on('focus', '.datetimepicker', function () {
        $(this).datetimepicker({
            dateFormat: 'yy-mm-dd',
            timeFormat: 'HH:mm:ss',
            changeYear: true,
            regional: "zh-TW"
        });
    });
}

function tooltipIni() {
    //$("[data-toggle='tooltip']").tooltip();
    //$(document).on('mouseover', "[data-toggle='tooltip']", function () {
    //    $("[data-toggle='tooltip']").tooltip();
    //})

    var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
    var tooltipList = tooltipTriggerList.map(function (tooltipTriggerEl) {
        return new bootstrap.Tooltip(tooltipTriggerEl)
    });
}

function isNull(obj) {
    if (obj === undefined || obj === null) {
        return true;
    }
    return false;
}

function isEmpty(obj) {
    if (obj === undefined || obj === null || obj === '') {
        return true;
    }
    return false;
}

function nvl(obj, a_newValue) {
    if (a_newValue === undefined) {
        var msg = ksijsLocalized.common.nvlMsg;
        swal(msg, '', 'warning').catch(swal.noop);
    }
    if (obj === undefined || obj === null || obj === '') {
        return a_newValue;
    }
    return obj;
}

//從Rows陣列中，找出某一個Row
function findRow(a_SrcArr, a_colName, a_value)
{
    if (isNull(a_SrcArr))
    {
        var msg = ksijsLocalized.common.findRowMsg;
        swal(msg, '', 'warning').catch(swal.noop);
        return null;
    }
    var l_return = null;
    angular.forEach(a_SrcArr, function (a_row) {
        if (a_row[a_colName] == a_value) {
            l_return = a_row;
        }
    })

    return l_return;
}

/*------------------------------------------------
   Scope 相關
------------------------------------------------*/
//hide QuModal
function hideQuModal()
{
    $('#quModal', parent.document).click(); //close modal
}

function showQuModal(a_zIndex) {
    //$('#quModal').zIndex(a_zIndex);
    $('#quModal').modal('show');
}



function showSearchModal() {
    $('#searchModal').modal('show');
}


//
function isQuModalShow(a_zIndex) {
    return $('#quModal').hasClass('in');
}

//使Grid All Select的checkbox不選
function unCheckGridAllSelected(a_gridId) {
    var l_grid = angular.element("." + a_gridId);
    var l_headerScope = $('.ngSelectionHeader', l_grid).scope();//angular.element(".ngSelectionHeader").scope();
    if (l_headerScope) l_headerScope.allSelected = false;
}

function getWindowLevel() {
    var i = 0;
    if (window == window.parent) {
        var i = 0;
    }
    else {
        i++;
        var l_obj = window.parent;
        if (l_obj != window.top) {
            i++;
            l_obj = l_obj.parent;
        }
    }
    return i;
}


function lPad(originalstr, length, strToPad) {
    while (originalstr.length < length)
        originalstr = strToPad + originalstr;
    return originalstr;
}

function rPad(originalstr, length, strToPad) {
    while (originalstr.length < length)
        originalstr = originalstr + strToPad;
    return originalstr;
}

//Set Focus by Name
function setFocusByName(a_objName) {
    setTimeout(function () { $("[name=" + a_objName + "]").eq(0).focus(); }, 10);
}


//將焦點放到第一個欄位
function setFocusFirst(a_FormType) {
    setTimeout(function () {
        var l_form = null;
        if (a_FormType == 'M')
        {
            l_form = $('form[name=masterForm]')[0];
            if (isNull(l_form))
            {
                swal(ksijsLocalized.common.setFocusFirstMsg1, '', 'warning').catch(swal.noop);
                return;
            }
        }
        else if (a_FormType == 'S')
        {
            l_form = $('form[name=searchForm]')[0];
            if (isNull(l_form)) {
                swal(ksijsLocalized.common.setFocusFirstMsg2, '', 'warning').catch(swal.noop);
                return;
            }
        }
        if (isNull(l_form)) return;
        ////將焦點放到第一個欄位
        for (var j = 0; j < l_form.length; j++) {
            if (!l_form[j].readonly != undefined && l_form[j].type != "hidden" && l_form[j].disabled != true && l_form[j].style.display != 'none' && !$(l_form[j]).hasClass("datepicker") && !$(l_form[j]).hasClass("datepicker-tw-ac") && !$(l_form[j]).hasClass("datepicker-tw-roc")) {
                l_form[j].focus();
                return;
            }
        }
    }, 500);
}

////將焦點放到Grid Row第一個欄位
function setFocusFirstByRow(a_row) {
    //var l_form = a_row.childNodes;
    //if (isNull(l_form)) return;
    ////將焦點放到第一個欄位
    setTimeout(function () {
        if (isNull(a_row.elm)) return;
        //Row Columns
        var l_cols = angular.element(a_row.elm[0].children);//.filter(function () { return this.nodeType !== 8; }); //Remove html comments for IE8
        for (var j = 0; j < l_cols.length; j++) {
            if (l_cols[j]) {
                var l_col = l_cols[j]
                //var l_cell = l_cols[j].children[1].children[0];
                var l_inputs = angular.element(l_col.children[1]).find('input');
                if (l_inputs.length > 0) {
                    for (var k = 0; k < l_inputs.length; k++) {
                        var l_cell = l_inputs[k];
                        if (!l_cell.readonly != undefined && l_cell.type != "hidden" && l_cell.disabled != true
                            && l_cell.display != 'none' && l_cell.tagName != 'I' && l_cell.tagName != 'DIV' && l_cell.tabIndex != -1
                            ) {
                            l_cell.focus();
                            return;
                        }
                    };//end each
                }
                else {
                    var l_selects = angular.element(l_col.children[1]).find('select');
                    if (l_selects.length > 0) {
                        for (var k = 0; k < l_selects.length; k++) {
                            var l_cell = l_selects[k];
                            if (!l_cell.readonly != undefined && l_cell.type != "hidden" && l_cell.disabled != true
                                && l_cell.display != 'none' && l_cell.tagName != 'I' && l_cell.tagName != 'DIV' && l_cell.tabIndex != -1
                                ) {
                                l_cell.focus();
                                break;
                            }
                        };//end each
                    }
                }
            }
        }
    }, 300);

    //for (var j = 0; j < l_form.length; j++) {
    //    if (!l_form[j].readonly != undefined && l_form[j].type != "hidden" && l_form[j].disabled != true
    //        && l_form[j].style.display != 'none' && l_form[j].tagName != 'I' && l_form[j].tagName != 'DIV'
    //        ) {            
    //        l_form[j].focus();
    //        return;
    //    }
    //}
}

function closePopupIfOpen(popupName) {
    if (typeof (window[popupName]) != 'undefined' && !window[popupName].closed) {
        window[popupName].close();
    }
}


function close_crviewer() {
    var myWindow = window.open('', '', 'top=20,left=150,width=800,height=600,scrollbars=no,resizable=no,menubar=no,status=no, location=no, addressbar=no');
    myWindow.close();
}

//開啟新視
function open_crviewer(a_par) {
    //closePopupIfOpen('MIS');
    //因為window.open用在IE8點第2次連結會有卡住問題，故改用location.href
    var myWindow = window.open('', '', 'top=20,left=150,width=800,height=600,scrollbars=no,resizable=yes,menubar=no,status=no, location=no, addressbar=no');
    myWindow.location.href = '';
    myWindow.focus();
    myWindow.location.href = '/System/crViewer' + a_par;

}

function getFormName(a_FormType) {
    if (a_FormType == 'M') {
        return 'masterForm';
    }
    else if (a_FormType == 'S') {
        return 'searchForm';
    }
    else return '';
}

//清空Form內的值
function resetSearchForm(a_scope) {
    var l_arg = new Object();
    l_arg = a_scope.searchData;
    l_arg.reset = true;
    a_scope.$broadcast('init_search', l_arg);

    if(l_arg.reset)
        copyValueWithExec(a_scope.searchData, a_scope.searchData_old, ["sortFields", "sortDirections", "pageSize", "currentPage", "reportKind"]);

    
    return;


    //用以下這種方式有問題
    //var l_form = null;
    //var l_formName = getFormName(a_FormType);
    //l_form = $('form[name=' + l_formName + ']')[0];
    //if (isNull(l_form)) {
    //  alert('找不到'+l_formName + '請修正程式！')
    //  return;
    //}

    //if (isNull(l_form)) return;
    //////將焦點放到第一個欄位
    //for (var j = 0; j < l_form.length; j++) {
    //    if (!l_form[j].readonly != undefined
    //        && l_form[j].type != "hidden" && l_form[j].type != "submit" && l_form[j].type != "reset" 
    //        && l_form[j].disabled != true && l_form[j].style.display != 'none') {
    //        l_form[j].value ="";
    //    }
    //}

}

function addLoading2DetailGrid()
{

    var l_loading =  $("<div class=\"loading\" ng-show=\"loading\"></div>");
    var l_loading_image =  $("<img class=\"loading-image\" ng-show=\"loading\" src=\"/images/ajax-loader.gif\" width=\"40\" height=\"40\" />");
    var l_d0 = $("#panelGridDetail0");
    l_d0.css('position', 'relative');
    if (!isNull(l_d0))
    {
        l_d0.append(l_loading);
        l_d0.append(l_loading_image);
    }
}

function newSpinner(a_target)
{
    var l_opts = {
        lines: 11, // The number of lines to draw
        length: 10, // The length of each line
        width: 5, // The line thickness
        radius: 20, // The radius of the inner circle
        corners: 1, // Corner roundness (0..1)
        rotate: 0, // The rotation offset
        direction: 1, // 1: clockwise, -1: counterclockwise
        color: '#CCF', // #rgb or #rrggbb or array of colors
        speed: 1, // Rounds per second
        trail: 45, // Afterglow percentage
        shadow: true, // Whether to render a shadow
        hwaccel: false, // Whether to use hardware acceleration
        className: 'spinner', // The CSS class to assign to the spinner
        zIndex: 2e9, // The z-index (defaults to 2000000000)
        top: '50%', // Top position relative to parent
        left: '50%' // Left position relative to parent
    };

    var l_spinner = new Spinner(l_opts).spin();
    a_target.append(l_spinner.el);
    return l_spinner;
}


function round(a_num, a_len) {
    var l_size = Math.pow(10, a_len);
    return Math.round(a_num * l_size) / l_size;
}

//攔截按鍵事件
function bindKeyDown() {
    // Prevent the backspace key from navigating back.
    $(document).unbind('keydown').bind('keydown', function (event) {
        var doPrevent = false;
        //backspace倒退鍵 - 防止go back
        if (event.keyCode === 8) {
            var d = event.srcElement || event.target;
            if ((d.tagName.toUpperCase() === 'INPUT' &&
                 (
                     d.type.toUpperCase() === 'TEXT' ||
                     d.type.toUpperCase() === 'PASSWORD' ||
                // d.type.toUpperCase() === 'FILE' ||
                     d.type.toUpperCase() === 'EMAIL' ||
                     d.type.toUpperCase() === 'SEARCH' ||
                     d.type.toUpperCase() === 'DATE')
                 ) ||
                 d.tagName.toUpperCase() === 'TEXTAREA') {
                doPrevent = d.readOnly || d.disabled;
            }
            else {
                doPrevent = true;
            }
        }
        //else if (event.keyCode === 13) {
        //    if ((d.tagName.toUpperCase() === 'INPUT' &&
        //        (
        //            d.type.toUpperCase() === 'TEXT' ||
        //            d.type.toUpperCase() === 'PASSWORD' ||
        //        // d.type.toUpperCase() === 'FILE' ||
        //            d.type.toUpperCase() === 'EMAIL' ||
        //            d.type.toUpperCase() === 'SEARCH' ||
        //            d.type.toUpperCase() === 'DATE')
        //        ) ||
        //        d.tagName.toUpperCase() === 'TEXTAREA') {
        //        doPrevent = true;
        //    }

        //enterToTab
        //var l_keyEvent = document.createEvent("Event");
        // This is a lovely method signature
        //l_keyEvent.initKeyboardEvent("onkeydown", true, true, window, 9, event.location, "", event.repeat, event.locale);
        // event.currentTarget.dispatchEvent(l_keyEvent);
        //  }
        //
        if (doPrevent) {
            event.preventDefault();
        }
    });
}

//此處放所有layout共通的documentReady事件
function documentReady_All() 
{
    $(document).ready(function () {

        if (isMobileCheck()) {
            $goTop.selectorName = "#goTopBtnM";
            $goTop.enable(true);
        } else{
            $goTop.enable(true);
        }
        

        swal.setDefaults({
            confirmButtonText: ksijsLocalized.public.swalConfirmButtonText,
            cancelButtonText: ksijsLocalized.public.swalCancelButtonText,
            allowOutsideClick: false
        })

        datepickerIni();
        datetimepickerIni();
        tooltipIni();
        //攔截按鍵事件
        bindKeyDown();

        function tog(v) { return v ? 'addClass' : 'removeClass'; }
        //在所有input text都加上清除扭
        $("input[type='text']").addClass('clearable');

        var clearableEvent = function () {
            if ($(this)[0].readOnly || $(this)[0].disabled) {
                return;
            }
            if (!$(this).hasClass('y')) $(this).addClass('t'); //第一次加載完後加上動畫
            $(this)[tog(this.value)]('x');
        };
        
        $(document)
            .on('focus', '.clearable', clearableEvent)
            .on('input', '.clearable', clearableEvent)
            .on('mousemove', '.x', function (e) {
                $(this)[tog(this.offsetWidth - 18 < e.clientX - this.getBoundingClientRect().left)]('onX');
            })
            .on('touchstart click', '.onX', function (ev) {
                ev.preventDefault();
                if ($(this).hasClass('number')) {
                    $(this).removeClass('x onX').val('0').change();
                } else {
                    $(this).removeClass('x onX').val('').change();
                }
            });

        //自動高度gridMaster
        //var resizeGridMasterTimer;
        //function resizeGridMaster() {
        //    var height = $("body").height() - 120;
        //    $(".gridMasterStyle").css("height", height + "px");
        //    //console.log("changeHeight:" + height);
        //}
        
        //if ($(".gridMasterStyle")) {
        //    resizeGridMaster();
        //    $(window).resize(function () {
        //        clearTimeout(resizeGridMasterTimer);
        //        resizeGridMasterTimer = setTimeout(resizeGridMaster, 500);
        //    });
        //}

        //按下Enter跳至下一項目
        if (ksiConfig.getValue("common_isInputEnterToNext")) {
            $('form[name=masterForm]').on('keypress', 'input:enabled,select:enabled', function (e) {
                if (e.which == 13) {
                    e.preventDefault();
                    // Get all focusable elements on the page
                    var $canfocus = $('form[name=masterForm] input[id]:enabled,form[name=masterForm] select[id]:enabled').not('.ngSelectionHeader,.ngSelectionCheckbox');
                    var index = $canfocus.index(this) + 1;
                    if (index >= $canfocus.length) index = 0;
                    $canfocus.eq(index).focus();

                    var ifTabExist = $canfocus[index].closest('.tab-pane');

                    if (ifTabExist != null && !$(ifTabExist).hasClass('active')) {
                        $('.nav-tabs a[href="#' + ifTabExist.id + '"]').tab('show');
                    }

                    $canfocus.eq(index).focus();
                }
            });

            $('form[name=searchForm]').on('keypress', 'input:enabled,select:enabled', function (e) {
                if (e.which == 13) {
                    e.preventDefault();
                    // Get all focusable elements on the page
                    var $canfocus = $('form[name=searchForm] input[id]:enabled,form[name=searchForm] select[id]:enabled').not('.ngSelectionHeader,.ngSelectionCheckbox');
                    var index = $canfocus.index(this) + 1;
                    if (index >= $canfocus.length) index = 0;
                    $canfocus.eq(index).focus();

                    var ifTabExist = $canfocus[index].closest('.tab-pane');

                    if (ifTabExist != null && !$(ifTabExist).hasClass('active')) {
                        $('.nav-tabs a[href="#' + ifTabExist.id + '"]').tab('show');
                    }

                    $canfocus.eq(index).focus();
                }
            });
        }
    });
}

//日期欄位輸入數字8碼會自動轉為日期格式
function ConvertDate(Date) {
    var l_DATE = $(Date).val();
    //有輸入 "/"、"-"的不轉換
    if (l_DATE.indexOf('/') != -1 || l_DATE.indexOf('-') != -1)
        return;
    //轉換日期格式
    if (l_DATE.length == 8) {
        $(Date).val(l_DATE.substr(0, 4) + '/' + l_DATE.substr(4, 2) + '/' + l_DATE.substr(6, 2));
        //移除必填警告
        $(Date).removeClass("ng-invalid");
        //Angular透過input來偵測值的變化，透過trigger來觸發angular綁值
        $(Date).trigger('input');
        return;
    }
}


function ifDirtyAndGo(e,callback,option)
{
    var l_masterForm = $('form[name=masterForm]');
    //警告是否存檔
    if (e != null && l_masterForm.hasClass('ng-dirty')) {
        var title = '[資料已修改]尚未儲存！仍要繼續嗎?';

        if (option) {
            if (option.title) {
                title = option.title;
            }
        }

        swal({
            title: title,
            type: 'info',
            showCloseButton: true,
            showCancelButton: true
        }).then(function () {
            e.stopImmediatePropagation();
            e.preventDefault();
            callback();
        }, function () { });
    } else {
        callback();
    }
}


function ifDirtyAndGo_forPrint(e) {
    var l_masterForm = $('form[name=masterForm]');
    //警告是否存檔
    if (l_masterForm.hasClass('ng-dirty')) {
        if (!window.confirm('[資料已修改]尚未儲存！列印時將以已儲存資料為主，仍要繼續嗎?')) {
            e.stopImmediatePropagation();
            e.preventDefault();
            return false;
        }
    }
    return true;
}

//稅額運算（傳入未稅金額）
function getTax_Net(a_Amt_Net) {
    if (isNull(a_Amt_Net)) return 0;
    var l_Amt = FloatDiv(a_Amt_Net, 1.05);
    var l_Tax = FloatMul(l_Amt, 0.05);
    return l_Tax;
}

//稅額運算（傳入含稅金額）
function getTax(a_Amt) {
    if (isNull(a_Amt)) return 0;
    var l_Amt = a_Amt;
    var l_Tax = FloatMul(l_Amt, 0.05);
    return l_Tax;
}
//取得目前選擇的語系
function getLang() {
    var l_Lang = nvl(window.sessionStorage["LANGUAGE"], 'zh-tw');
    return l_Lang;
}

//數值進位(number=數值，fractionDigits=小數幾位) 用.toFixed進位有時會出問題
function round2(number, fractionDigits) {
    return round(number * Math.pow(10, fractionDigits)) / Math.pow(10, fractionDigits);
}

//為jQuery加上自訂的selector :focusable
jQuery.extend(jQuery.expr[':'], {
    focusable: function (el, index, selector) {
        return $(el).is('a, button, :input, [tabindex]');
    }
});

//檢查是否為行動裝置
window.isMobileCheck = function () {
    var check = false;
    (function (a) {
        if (/(android|bb\d+|meego).+mobile|avantgo|bada\/|blackberry|blazer|compal|elaine|fennec|hiptop|iemobile|ip(hone|od)|ipad|iris|kindle|Android|Silk|lge |maemo|midp|mmp|netfront|opera m(ob|in)i|palm( os)?|phone|p(ixi|re)\/|plucker|pocket|psp|series(4|6)0|symbian|treo|up\.(browser|link)|vodafone|wap|windows (ce|phone)|xda|xiino/i.test(navigator.userAgent)
            || /1207|6310|6590|3gso|4thp|50[1-6]i|770s|802s|a wa|abac|ac(er|oo|s\-)|ai(ko|rn)|al(av|ca|co)|amoi|an(ex|ny|yw)|aptu|ar(ch|go)|as(te|us)|attw|au(di|\-m|r |s )|avan|be(ck|ll|nq)|bi(lb|rd)|bl(ac|az)|br(e|v)w|bumb|bw\-(n|u)|c55\/|capi|ccwa|cdm\-|cell|chtm|cldc|cmd\-|co(mp|nd)|craw|da(it|ll|ng)|dbte|dc\-s|devi|dica|dmob|do(c|p)o|ds(12|\-d)|el(49|ai)|em(l2|ul)|er(ic|k0)|esl8|ez([4-7]0|os|wa|ze)|fetc|fly(\-|_)|g1 u|g560|gene|gf\-5|g\-mo|go(\.w|od)|gr(ad|un)|haie|hcit|hd\-(m|p|t)|hei\-|hi(pt|ta)|hp( i|ip)|hs\-c|ht(c(\-| |_|a|g|p|s|t)|tp)|hu(aw|tc)|i\-(20|go|ma)|i230|iac( |\-|\/)|ibro|idea|ig01|ikom|im1k|inno|ipaq|iris|ja(t|v)a|jbro|jemu|jigs|kddi|keji|kgt( |\/)|klon|kpt |kwc\-|kyo(c|k)|le(no|xi)|lg( g|\/(k|l|u)|50|54|\-[a-w])|libw|lynx|m1\-w|m3ga|m50\/|ma(te|ui|xo)|mc(01|21|ca)|m\-cr|me(rc|ri)|mi(o8|oa|ts)|mmef|mo(01|02|bi|de|do|t(\-| |o|v)|zz)|mt(50|p1|v )|mwbp|mywa|n10[0-2]|n20[2-3]|n30(0|2)|n50(0|2|5)|n7(0(0|1)|10)|ne((c|m)\-|on|tf|wf|wg|wt)|nok(6|i)|nzph|o2im|op(ti|wv)|oran|owg1|p800|pan(a|d|t)|pdxg|pg(13|\-([1-8]|c))|phil|pire|pl(ay|uc)|pn\-2|po(ck|rt|se)|prox|psio|pt\-g|qa\-a|qc(07|12|21|32|60|\-[2-7]|i\-)|qtek|r380|r600|raks|rim9|ro(ve|zo)|s55\/|sa(ge|ma|mm|ms|ny|va)|sc(01|h\-|oo|p\-)|sdk\/|se(c(\-|0|1)|47|mc|nd|ri)|sgh\-|shar|sie(\-|m)|sk\-0|sl(45|id)|sm(al|ar|b3|it|t5)|so(ft|ny)|sp(01|h\-|v\-|v )|sy(01|mb)|t2(18|50)|t6(00|10|18)|ta(gt|lk)|tcl\-|tdg\-|tel(i|m)|tim\-|t\-mo|to(pl|sh)|ts(70|m\-|m3|m5)|tx\-9|up(\.b|g1|si)|utst|v400|v750|veri|vi(rg|te)|vk(40|5[0-3]|\-v)|vm40|voda|vulc|vx(52|53|60|61|70|80|81|83|85|98)|w3c(\-| )|webc|whit|wi(g |nc|nw)|wmlb|wonu|x700|yas\-|your|zeto|zte\-/i.test(a.substr(0, 4))) check = true; })(navigator.userAgent || navigator.vendor || window.opera);
    return check;
};

//檢查是否為行動裝置或平板電腦
window.isMobileOrTabletCheck = function () {
    var check = false;
    (function (a) { if (/(android|bb\d+|meego).+mobile|avantgo|bada\/|blackberry|blazer|compal|elaine|fennec|hiptop|iemobile|ip(hone|od)|iris|kindle|lge |maemo|midp|mmp|mobile.+firefox|netfront|opera m(ob|in)i|palm( os)?|phone|p(ixi|re)\/|plucker|pocket|psp|series(4|6)0|symbian|treo|up\.(browser|link)|vodafone|wap|windows ce|xda|xiino|android|ipad|playbook|silk/i.test(a) || /1207|6310|6590|3gso|4thp|50[1-6]i|770s|802s|a wa|abac|ac(er|oo|s\-)|ai(ko|rn)|al(av|ca|co)|amoi|an(ex|ny|yw)|aptu|ar(ch|go)|as(te|us)|attw|au(di|\-m|r |s )|avan|be(ck|ll|nq)|bi(lb|rd)|bl(ac|az)|br(e|v)w|bumb|bw\-(n|u)|c55\/|capi|ccwa|cdm\-|cell|chtm|cldc|cmd\-|co(mp|nd)|craw|da(it|ll|ng)|dbte|dc\-s|devi|dica|dmob|do(c|p)o|ds(12|\-d)|el(49|ai)|em(l2|ul)|er(ic|k0)|esl8|ez([4-7]0|os|wa|ze)|fetc|fly(\-|_)|g1 u|g560|gene|gf\-5|g\-mo|go(\.w|od)|gr(ad|un)|haie|hcit|hd\-(m|p|t)|hei\-|hi(pt|ta)|hp( i|ip)|hs\-c|ht(c(\-| |_|a|g|p|s|t)|tp)|hu(aw|tc)|i\-(20|go|ma)|i230|iac( |\-|\/)|ibro|idea|ig01|ikom|im1k|inno|ipaq|iris|ja(t|v)a|jbro|jemu|jigs|kddi|keji|kgt( |\/)|klon|kpt |kwc\-|kyo(c|k)|le(no|xi)|lg( g|\/(k|l|u)|50|54|\-[a-w])|libw|lynx|m1\-w|m3ga|m50\/|ma(te|ui|xo)|mc(01|21|ca)|m\-cr|me(rc|ri)|mi(o8|oa|ts)|mmef|mo(01|02|bi|de|do|t(\-| |o|v)|zz)|mt(50|p1|v )|mwbp|mywa|n10[0-2]|n20[2-3]|n30(0|2)|n50(0|2|5)|n7(0(0|1)|10)|ne((c|m)\-|on|tf|wf|wg|wt)|nok(6|i)|nzph|o2im|op(ti|wv)|oran|owg1|p800|pan(a|d|t)|pdxg|pg(13|\-([1-8]|c))|phil|pire|pl(ay|uc)|pn\-2|po(ck|rt|se)|prox|psio|pt\-g|qa\-a|qc(07|12|21|32|60|\-[2-7]|i\-)|qtek|r380|r600|raks|rim9|ro(ve|zo)|s55\/|sa(ge|ma|mm|ms|ny|va)|sc(01|h\-|oo|p\-)|sdk\/|se(c(\-|0|1)|47|mc|nd|ri)|sgh\-|shar|sie(\-|m)|sk\-0|sl(45|id)|sm(al|ar|b3|it|t5)|so(ft|ny)|sp(01|h\-|v\-|v )|sy(01|mb)|t2(18|50)|t6(00|10|18)|ta(gt|lk)|tcl\-|tdg\-|tel(i|m)|tim\-|t\-mo|to(pl|sh)|ts(70|m\-|m3|m5)|tx\-9|up(\.b|g1|si)|utst|v400|v750|veri|vi(rg|te)|vk(40|5[0-3]|\-v)|vm40|voda|vulc|vx(52|53|60|61|70|80|81|83|85|98)|w3c(\-| )|webc|whit|wi(g |nc|nw)|wmlb|wonu|x700|yas\-|your|zeto|zte\-/i.test(a.substr(0, 4))) check = true; })(navigator.userAgent || navigator.vendor || window.opera);
    return check;
};

//置頂
window.$goTop = {
    selectorName: "#goTopBtn",

    enable: function (bool) {
        if (bool === false) {
            $(this.selectorName).unbind("click", this.goTop);
            window.document.body.removeEventListener('scroll', this.scrollListener, false)
        }
        $(this.selectorName).on("click", this.goTop);
        window.document.body.addEventListener('scroll', this.scrollListener, false)
    },

    scrollListener: function () {
        if (document.body.scrollTop > 120 || document.documentElement.scrollTop > 120) {
            if (!$(window.$goTop.selectorName).hasClass("display")) {
                $(window.$goTop.selectorName).addClass("display");
            }
        } else {
            if ($(window.$goTop.selectorName).hasClass("display")) {
                $(window.$goTop.selectorName).removeClass("display");
            }
        }
    },

    goTop: function () {
        document.body.scrollTop = 0; // For Safari
        document.documentElement.scrollTop = 0; // For Chrome, Firefox, IE and Opera
    }
};

jQuery.fn.extend({
    addClearable: function () {
        var target = $(this);
        var clearableEvent = function () {
            if (!$(this).hasClass('y')) $(this).addClass('t'); //第一次加載完後加上動畫
            $(this)[tog(this.value)]('x');
        };
        function tog(v) { return v ? 'addClass' : 'removeClass'; }
        target.on('focus', '.clearable', clearableEvent)
            .on('input', '.clearable', clearableEvent)
            .on('mousemove', '.x', function (e) {
                $(this)[tog(this.offsetWidth - 18 < e.clientX - this.getBoundingClientRect().left)]('onX');
            })
            .on('touchstart click', '.onX', function (ev) {
                ev.preventDefault();
                if ($(this).hasClass('number')) {
                    $(this).removeClass('x onX').val('0').change();
                } else {
                    $(this).removeClass('x onX').val('').change();
                }
            });
    }
});

var mnuIdToken = '';
/*
* Ksijs JavaScript Addon
* Template
* 
* @版本:v1.0.0
* @更新日期:
* @說明:
*       NgGrid欄位Template
*       
*/

'use strict';


function getCellTemplate(a_maxLen) {
    return "<input ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" maxlength=\"" + a_maxLen.toString() + "\" ng-focus=\"setOldValue($event)\"/>";
}

function getCellTemplate2(a_col_Name, a_error_Msg, a_maxLen) {
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" maxlength=\"" + a_maxLen.toString() + "\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-focus=\"setOldValue($event)\" />" +
           "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Qubtn(a_col_Name, a_error_Msg, a_maxLen, a_sender) {
    return "<div class=\"input-group\">" +
           "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" maxlength=\"" + a_maxLen.toString() + "\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-focus=\"setOldValue($event)\" />" +
           "<span class=\"input-group-addon btn btn-info \" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-click=\"doQuModal_D(\'" + a_sender + "\')\" >" +
           "<span class=\"caret\"></span> </span>" +
           "</div>" +
           "<i class=\"fa-solid fa-triangle-exclamation error-icon-left\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";

}

//明細Grid 有子查詢按鍵_按鍵不控管是否唯讀
function getCellTemplate_Qubtn_NoReadOnly(a_col_Name, a_error_Msg, a_maxLen, a_sender) {
    return "<div class=\"input-group\">" +
           "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" maxlength=\"" + a_maxLen.toString() + "\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-focus=\"setOldValue($event)\" />" +
           "<span class=\"input-group-addon btn btn-info\" ng-click=\"doQuModal_D(\'" + a_sender + "\')\" >" +
           "<span class=\"caret\"></span> </span>" +
           "</div>" +
          "<i class=\"fa-solid fa-triangle-exclamation error-icon\" style=\"left: -24px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Select(a_option) {
    return "<select id=\"{{$parent.$parent.gridId}}_col.field\" ng-model=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-options='m.KEY as m.DESC for m in " + a_option + "' ng-focus=\"setOldValue($event)\">"
           + "<option value=\"\"></option>"
           + "</select>";
}

function getCellTemplate_Select2(a_col_Name, a_error_Msg, a_option) {
    return "<select id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-options='m.KEY as m.DESC for m in " + a_option + "' ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-change=\"onCellSelectChanged(this)\" ng-focus=\"setSelectOldValue(COL_FIELD)\">"
           + "<option value=\"\"></option>"
           + "</select>"
           + "<i class=\"fa-solid fa-triangle-exclamation error-icon-left\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Select_Linked(a_col_Name, a_error_Msg, a_option,onchange) {
    return "<select id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-options='m.KEY as m.DESC for m in " + a_option + "' ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-init=\"onCellSelectChanged(this);" + onchange + "\" ng-change=\"onCellSelectChanged(this);" + onchange + "\" ng-focus=\"setSelectOldValue(COL_FIELD)\">"
           + "<option value=\"\"></option>"
           + "</select>"
           + "<i class=\"fa-solid fa-triangle-exclamation error-icon-left\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Select_Group(a_col_Name, a_error_Msg, a_option) {
    return "<select id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-options='m.KEY as m.DESC group by m.GROUP for m in " + a_option + "' ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-change=\"onCellSelectChanged(this)\" ng-focus=\"setSelectOldValue(COL_FIELD)\">" +
           + "<option value=\"\"></option>"
           + "</select>"
           + "<i class=\"fa-solid fa-triangle-exclamation error-icon-left\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>" ;
}

function getCellTemplate_Select_FilterByField(a_col_Name, a_error_Msg, a_option, a_filter_FieldName) {
    return "<select id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-options='m.KEY as m.DESC for m in " + a_option + "| filter: {GROUP:row.entity." + a_filter_FieldName + "}' ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-change=\"onCellSelectChanged(this,'{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-focus=\"setSelectOldValue(COL_FIELD)\">" +
           + "<option value=\"\"></option>"
           + "</select>"
           + "<i class=\"fa-solid fa-triangle-exclamation error-icon-left\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

//Filter By Function
function getCellTemplate_Select_Filter(a_col_Name, a_error_Msg, a_option, a_filter) {
    return "<select id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-options='m.KEY as m.DESC for m in " + a_option + "| filter: " + a_filter + "(KEY, row.entity)' ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-change=\"onCellSelectChanged(this,'{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-focus=\"setOldValue($event)\">" +
           + "<option value=\"\"></option>"
           + "</select>"
           + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Select_NoEmpty(a_col_Name, a_error_Msg, a_option) {
    return "<select id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-options='m.KEY as m.DESC for m in " + a_option + "' ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-change=\"onCellSelectChanged(this)\" ng-focus=\"setOldValue($event)\">"
           + "</select>"
           + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

//----------Combobox--------------------------------------------

function getCellTemplate_Combobox(a_option) {
    return "<ui-select id=\"{{$parent.$parent.gridId}}_col.field\" ng-click=\"row.toggleSelected($event)\" ng-model=\"COL_FIELD\" theme=\"bootstrap\" ng-change=\"onCellSelectChanged(this)\" ng-focus=\"setSelectOldValue(COL_FIELD)\"> "
        + " <ui-select-match placeholder=\"選擇...\">{{ $select.selected.DESC }}</ui-select-match>"
        + " <ui-select-choices position=\"down\" repeat=\"m.KEY as m in " + a_option + " | propsFilter: { KEY: $select.search, DESC: $select.search }\"> "
        + " <div ng-bind-html=\"m.DESC | highlight: $select.search\"></div> "
        + " </ui-select-choices></ui-select> ";
}

function getCellTemplate_Combobox2(a_col_Name, a_error_Msg, a_option) {
    return "<div><ui-select id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-click=\"row.toggleSelected($event)\" ng-model=\"COL_FIELD\" theme=\"bootstrap\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-change=\"onCellSelectChanged(this)\" ng-focus=\"setSelectOldValue(COL_FIELD)\"> "
        + " <ui-select-match placeholder=\"選擇...\">{{ $select.selected.DESC }}</ui-select-match>"
        + " <ui-select-choices position=\"down\" repeat=\"m.KEY as m in " + a_option + " | propsFilter: { KEY: $select.search, DESC: $select.search }\"> "
        + " <div ng-bind-html=\"m.DESC | highlight: $select.search\"></div> "
        + " </ui-select-choices></ui-select> "
        + " <i class=\"fa-solid fa-triangle-exclamation error-icon-left\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i></div> ";
}

function getCellTemplate_Combobox_Group(a_col_Name, a_error_Msg, a_option,groupField) {
    return "<ui-select id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-click=\"row.toggleSelected($event)\" ng-model=\"COL_FIELD\" theme=\"bootstrap\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-change=\"onCellSelectChanged(this)\" ng-focus=\"setSelectOldValue(COL_FIELD)\"> "
        + " <ui-select-match placeholder=\"選擇...\">{{ $select.selected.DESC }}</ui-select-match>"
        + " <ui-select-choices position=\"down\" group-by=\"'" + groupField + "'\" repeat=\"m.KEY as m in " + a_option + " | propsFilter: { KEY: $select.search, DESC: $select.search }\"> "
        + " <div ng-bind-html=\"m.DESC | highlight: $select.search\"></div> "
        + " </ui-select-choices></ui-select> "
        + " <i class=\"fa-solid fa-triangle-exclamation error-icon-left\" style=\"left: 10px;\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i> ";
}


function getCellTemplate_CB(a_col_Name) {
    return "<div class=\"checkBoxCell\"><input type=\"checkbox\" ng-model=\"COL_FIELD\" grid-cell-checkbox=\"COL_FIELD\" ng-true-value=\"'Y'\" ng-false-value=\"'N'\" ng-change=\"onCellSelectChanged(this,\'{{$parent.$parent.gridId}}\',row.entity,'" + a_col_Name + "\')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-focus=\"setOldValue($event)\" /></div>";
}


function getCellTemplate_CB2(a_col_Name, a_true, a_false) {
    return "<input type=\"checkbox\" class=\"checkBoxCell\" ng-model=\"COL_FIELD\" grid-cell-checkbox=\"COL_FIELD\" ng-true-value=\"" + a_true + "\" ng-false-value=\""+a_false + "\" ng-change=\"onCellSelectChanged(this,\'{{$parent.$parent.gridId}}\',row.entity,'" + a_col_Name + "\')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-focus=\"setOldValue($event)\" />";
 }

//true =1, false =0
//此方式需搭配watch使用
//function getCellTemplate_CB10(a_col_Name) {
    //return "<input type=\"checkbox\" class=\"checkBoxCell\" ng-model=\"COL_FIELD\" grid-cell-checkbox=\"COL_FIELD\" ng-true-value=\"1\" ng-false-value=\"0\" ng-checked=\"COL_FIELD == 1||COL_FIELD == '1'\" ng-change=\"onCellSelectChanged(this,\'{{$parent.$parent.gridId}}\',row.entity,'" + a_col_Name + "\')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-focus=\"setOldValue($event)\" />";
///}

function getCellTemplate_Integer(a_col_Name, a_error_Msg) {
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" select-on-focus class=\"form-control\" ng-model=\"COL_FIELD\" onlyInteger ng-focus=\"setOldValue($event)\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-change=\"onChangeGridCell(this,row.entity, '" + a_col_Name + "',COL_FIELD)\" />"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Number() {
    return "<input ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\"  only-number ng-focus=\"setOldValue($event)\" />"
    + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Number(a_col_Name, a_error_Msg, a_length) {
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-number maxlength=\"" + a_length.toString() + "\" ng-focus=\"setOldValue($event)\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" />"
    + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Number_F_testOnBlur(a_col_Name, a_length, a_error_Msg) {
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" select-on-focus class=\"form-control\" ng-model=\"COL_FIELD\" only-number" + a_length.toString() + " ng-focus=\"setOldValue($event)\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-blur=\"onBlurGridCell(this,row.entity, '" + a_col_Name + "',$event)\"  ng-change=\"onChangeGridCell(this,row.entity, '" + a_col_Name + "',COL_FIELD)\"/>"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

//正整數
function getCellTemplate_PNumber(a_col_Name, a_error_Msg, a_length) {
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-number maxlength=\"" + a_length.toString() + "\" ng-focus=\"setOldValue($event)\" onfocus=\"$(this).select();\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"canEdit_D('{{$parent.$parent.gridId}}',infor,'" + a_col_Name + "') || isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" only-p-integer />"
    + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}


//a_Int:整數位數
//a_Dec:小數位數
function getCellTemplate_Money(a_col_Name, a_error_Msg, a_length, a_Int, a_Dec) {
    if (a_Int && a_Dec) {
        return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-money-onblur only-money-int=\"" + a_Int + "\" only-money-dec=\"" + a_Dec + "\" maxlength=\"" + a_length.toString() + "\" ng-focus=\"setOldValue($event);\" onfocus=\"$(this).select();\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" />"
+ "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
    } else {
        return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-money-onblur maxlength=\"" + a_length.toString() + "\" ng-focus=\"setOldValue($event)\" onfocus=\"$(this).select();\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" />"
   + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
    }
}


function getCellTemplate_Number_F(a_col_Name, a_length, a_error_Msg) {
    //return "<input id=\"{{$parent.$parent.gridId}}_" + col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-required=\"true\" only-number />"
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-number=\"" + a_length.toString() + "\" ng-focus=\"setOldValue($event)\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" />"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Number2(a_col_Name, a_error_Msg) {
    //return "<input id=\"{{$parent.$parent.gridId}}_" + col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-required=\"true\" only-number />"
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-number ng-focus=\"setOldValue($event)\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" />"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Number3(a_col_Name, a_error_Msg) {
    //return "<input id=\"{{$parent.$parent.gridId}}_" + col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-required=\"true\" only-number />"
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-number3 ng-focus=\"setOldValue($event)\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" />"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}

function getCellTemplate_Number4(a_col_Name, a_error_Msg) {
    //return "<input id=\"{{$parent.$parent.gridId}}_" + col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" class=\"form-control\" ng-model=\"COL_FIELD\" ng-required=\"true\" only-number />"
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-number4 ng-focus=\"setOldValue($event)\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" />"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>";
}
/*
function getCellTemplate_Date(){
    return "<ng-form name=\"dateForm\"> " +
    "<input id=\"COL_FIELD\" name=\"test\" ng-input=\"COL_FIELD\" class=\"form-control datepicker\" ng-model=\"COL_FIELD\" only-date />" +
    "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"dateForm.COL_FIELD.$error.required\" data-bs-toggle=\"tooltip\" data-bs-placement\=\"right\" title=\"【日期參數1】不可空白!\"></i>" +
    "<i class=\"fa-solid fa-triangle-exclamation error-icon\"  data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【日期參數1】有誤!\"></i>" +
    "</ng-form>";
}
*/
function getCellTemplate_Date(a_col_Name, a_error_Msg) {
    //return "<input id=\"{{$parent.$parent.gridId}}_" + col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" class=\"form-control datepicker\" ng-model=\"COL_FIELD\" ng-required=\"true\" only-date />"
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"cell_DateClick(row, $event) \" class=\"form-control datepicker\" ng-model=\"COL_FIELD\" only-date select-on-focus ng-focus=\"setOldValue($event)\"  ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\"/>"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError_Date('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】有誤!\"></i>";
}

function getCellTemplate_DateTW(a_col_Name, a_error_Msg) {
    //return "<input id=\"{{$parent.$parent.gridId}}_" + col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" class=\"form-control datepicker\" ng-model=\"COL_FIELD\" ng-required=\"true\" only-date />"
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" ng-input=\"COL_FIELD\" ng-click=\"cell_DateClick(row, $event) \" class=\"form-control datepicker-tw-roc\" ng-model=\"COL_FIELD\" only-date-tw select-on-focus ng-focus=\"setOldValue($event)\"  ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\"  only-date-tw/>"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>"
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError_Date('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】有誤!\"></i>";
}

function getCellTemplate_DateTime() {
    return "<input ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-date-time select-on-focus ng-focus=\"setOldValue($event)\" />";
}

function getCellTemplate_DateTime2(a_col_Name, a_error_Msg) {
    return "<input ng-input=\"COL_FIELD\" ng-click=\"row.toggleSelected($event)\" class=\"form-control\" ng-model=\"COL_FIELD\" only-date-time select-on-focus ng-focus=\"setOldValue($event)\"  ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\"/>" +
         + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>"
        ;
}
function getCellTemplate_DateTime3(a_col_Name, a_error_Msg) {
    return "<input id=\"{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}\" type=\"text\" class=\"form-control datetimepicker\" ng-model=\"COL_FIELD\" ng-required=\"isRequired_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'" + a_col_Name + "')\" only-date-time />"
        + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】不可空白!\"></i>"
        + "<i class=\"fa-solid fa-triangle-exclamation error-icon\" ng-show=\"isCellError_Date('{{$parent.$parent.gridId}}_" + a_col_Name + "_{{$parent.$index}}')\" data-bs-toggle=\"tooltip\" data-bs-placement=\"right\" title=\"【" + a_error_Msg + "】有誤!\"></i>";
}

//a_Content eg:{{\COL_FIELD\}}
function getCellTemplate_Common_lbl(a_Content) {
    if (a_Content) {
        return "<div class=\"ngCellText\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;\" >" + a_Content + "</span></div>";
    } else {
        return "<div class=\"ngCellText\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;\" >"+"{{\COL_FIELD\}}"+"</span></div>";
    }
}

//民國7碼yyymmdd轉yyy/mm/dd
function getCellTemplate_DateTime_lbl_tw() {
    return "<div class=\"ngCellText\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;\" >{{\COL_FIELD| twDateFilter\}}</span></div>";
}

//金額格式
function getCellTemplate_Money_lbl(a_fractionSize) {
    if (typeof a_fractionSize == undefined || a_fractionSize === null || a_fractionSize === "") {
        return "<div class=\"ngCellText\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;text-align:right;float:right;\" >{{\COL_FIELD| number\}}</span></div>";
    } else {
        return "<div class=\"ngCellText\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;text-align:right;float:right;\" >{{\COL_FIELD| number:" + a_fractionSize + "\}}</span></div>";
    }
    
}

function getCellTemplate_DateTime_lbl() {
    return "<div class=\"ngCellText\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;\" >{{\COL_FIELD| date:'yyyy/MM/dd HH:mm:ss'\}}</span></div>";
}

function getCellTemplate_Date_lbl() {
    return "<div class=\"ngCellText\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;\" >{{\COL_FIELD| date:'yyyy/MM/dd'\}}</span></div>";
}

function getCellTemplate_Int_lbl() {
    return "<div class=\"ngCellText number\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;\" >{{\COL_FIELD| number : 0\}}</span></div>";
}

//
function getCellTemplate_Num_lbl(a_fra) {
    return "<div class=\"ngCellText number\"  ng-click=\"row.toggleSelected($event)\" ><span ng-cell-text=\"\" class=\"ng-binding\" style=\"cursor: default;\" >{{\COL_FIELD| number : " + a_fra + "\}}</span></div>";
}

function getCellTemplate_RemoveRow() {
    return "<button class='btn btn-link cellBtn'  type='button' ng-click='doRemoveRow($event)' ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'BTN_DEL')\"  tabindex=\"-1\"><i class='fa-solid fa-xmark'></i></button>";
    //return "<i class='fa-solid fa-xmark cellBtn' ng-click='doRemoveRow($event)' ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'BTN_DEL')\" tabindex=\"-1\"></i>";
}

//批次程式使用
function getCellTemplate_RemoveRowBatch() {
    return "<button class='btn btn-link cellBtn'  type='button' ng-click='doRemoveRowBatch($event)' ng-disabled=\"isReadOnly('{{$parent.$parent.gridId}}',row.entity,'BTN_DEL')\"  tabindex=\"-1\"><i class='fa-solid fa-xmark'></i></button>";
}

function getCellTemplate_CopyRow() {
    return "<button class='btn btn-link cellBtn'  type='button' ng-click='doCopyRow($event)' ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'BTN_COPY')\" tabindex=\"-1\"><i class='fa-solid fa-plus'></i></button>";
    //return "<i class='fa-solid fa-plus cellBtn' ng-click='doCopyRow($event)' tabindex=\"-1\"></i>";
}

function getCellTemplate_GetRow() {
    return "<button class='btn btn-link cellBtn'  type='button' ng-click='doGetRow($event)' ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'BTN_GETROW')\" tabindex=\"-1\"><i class='glyphicon glyphicon-download-alt'></i></button>";
    // return "<i class='fa-solid fa-download cellBtn' ng-click='doGetRow($event)' tabindex=\"-1\">選</i>";
}
//欄位連結
function getCellTemplate_href() {
    return '<div  class=\"ngCellText\" ><a ng-click="ShowField(row.entity,col.field);" style="color:red" href="#">{{row.entity[col.field]}}</a></div>';
}

function getHeaderCellTemplate_Multi_Line() {
    var l_myHeaderCellTemplate = '<div class="ngHeaderSortColumn {{col.headerClass}}" ng-style="{cursor: col.cursor}" ng-class="{ ngSorted: !noSortVisible }">' +
  '<div ng-click="col.sort($event)" ng-class="\'colt\' + col.index" class="ngHeaderText"><div style="white-space: normal">{{col.displayName}}</div></div>' +
  '<div class="ngSortButtonDown" ng-show="col.showSortButtonDown()"></div>' +
  '<div class="ngSortButtonUp" ng-show="col.showSortButtonUp()"></div>' +
  '<div class="ngSortPriority">{{col.sortPriority}}</div>' +
  '</div>' +
  '<div ng-show="col.resizable" class="ngHeaderGrip" ng-click="col.gripClick($event)" ng-mousedown="col.gripOnMouseDown($event)"></div>';
    return l_myHeaderCellTemplate;
}

function getMenuTemplate() {
    var l_Template = "<div ng-show=\"showColumnMenu || showFilter\"  class=\"ngHeaderButton\" ng-click=\"toggleShowMenu()\">\r" +
  "\n" +
  "    <div><span style=\"margin:5px; color:navy\" class=\"glyphicon glyphicon-th\" aria-hidden=\"true\"></div>\r" +
  "\n" +
  "</div>\r" +
  "\n" +
  "<div ng-show=\"showMenu\" class=\"ngColMenu\">\r" +
  "\n" +
  "    <div ng-show=\"showFilter\">\r" +
  "\n" +
  "        <input placeholder=\"{{i18n.ngSearchPlaceHolder}}\" type=\"text\" ng-model=\"filterText\"/>\r" +
  "\n" +
  "    </div>\r" +
  "\n" +
  "    <div ng-show=\"showColumnMenu\">\r" +
  "\n" +
  "        <span class=\"ngMenuText\">{{i18n.ngMenuText}}</span>\r" +
  "\n" +
  "        <ul class=\"ngColList\">\r" +
  "\n" +
  "            <li class=\"ngColListItem\" ng-repeat=\"col in columns | ngColumns\">\r" +
  "\n" +
  "                <label><input ng-disabled=\"col.pinned\" type=\"checkbox\" class=\"ngColListCheckbox\" ng-model=\"col.visible\"/>{{col.displayName}}</label>\r" +
  "\n" +
  //"\t\t\t\t<a title=\"Group By\" ng-class=\"col.groupedByClass()\" ng-show=\"col.groupable && col.visible\" ng-click=\"groupBy(col)\"></a>\r" +
  //"\n" +
  //"\t\t\t\t<span class=\"ngGroupingNumber\" ng-show=\"col.groupIndex > 0\">{{col.groupIndex}}</span>          \r" +
  "\n" +
  "            </li>\r" +
  "\n" +
  "        </ul>\r" +
  "\n" +
  "    </div>\r" +
  "\n" +
  "</div>";
    return l_Template;
}

//明細Header Checkbox
function getCheckboxHeaderTemplate() {
    var l_checkboxHeaderTemplate =
      "<input class=\"ngSelectionHeader\" type=\"checkbox\" ng-show=\"multiSelect\" ng-model=\"allSelected\" ng-change=\"toggleSelectAll(allSelected)\" ng-disabled=\"master.allReadOnly\"/>"
    return l_checkboxHeaderTemplate;
}

//明細Checkbox
function getCheckboxCellTemplate() {
    var l_checkboxCellTemplate =
      "<div class=\"ngSelectionCell\"><input tabindex=\"-1\" class=\"ngSelectionCheckbox\" type=\"checkbox\" ng-checked=\"row.selected\" ng-disabled=\"isReadOnly_D('{{$parent.$parent.gridId}}',row.entity,'BTN_CHECK')\"/></div>";
    return l_checkboxCellTemplate;
}
/*
* Ksijs Angularjs JavaScript Addon
* Directive
* 
* @版本:v1.0.0
* @更新日期:
* @說明:
*       模組會用到的directive都放這裡
*/
'use strict';

angular.module('ksijs.directive', [])

//--directive ----------------------------------------------------------------------------------------------------
//按鍵確認（例:確定要刪除這一筆?）
//confirmed-click="doDelete()" ng-confirm-click="確定刪除這筆資料嗎?"
.directive('ngConfirmClick', [
  function () {
      return {
          priority: -1,
          restrict: 'A',
          link: function (a_scope, a_element, a_attr) {
              var l_msg = a_attr.ngConfirmClick;
              var l_clickAction = a_attr.confirmedClick;
              a_element.bind('click', function (e) {
                  if (window.confirm(l_msg)) {
                      a_scope.$eval(l_clickAction)
                  }
                  else {
                      e.stopImmediatePropagation();
                      e.preventDefault();
                  }
              });
          }
      };
  }])



//限制只可輸入數值-小數點2位（例:'123.02'）
//來源:http://plnkr.co/edit/xjx2dzVAJ0gM6j9Jbxrq?p=preview
.directive('onlyNumber', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                if (angular.isUndefined(a_newText) || a_newText === '' || a_newText === null || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                else {
                    //可輸入負號、數字、小數點、小數點後2位
                    if (RegExp(/^(-?\d*(\.\d{0,2})?)$/).test(a_newText) && (!isNaN(l_f)) || a_newText === '-') {
                        //排除01，-01
                        if (((a_newText.length == 2) && (a_newText.substr(0, 1) == '0') && (a_newText.substr(1, 1) != '.')) || ((a_newText.length == 3) && (a_newText.substr(0, 1) == '-') && (a_newText.substr(1, 1) == '0') && (a_newText.substr(2, 1) != '.'))) {
                            ngModelCtrl.$setViewValue(l_old);
                            ngModelCtrl.$render();
                            return l_old;
                        } else
                            if (a_newText === '-') {
                                return null
                            }
                            else return a_newText;
                    } else {
                        ////console.log('nie');
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
        }
    }
})



//限制只可輸入數值-小數點1位（例:'123.3'）
//來源:http://plnkr.co/edit/xjx2dzVAJ0gM6j9Jbxrq?p=preview
.directive('onlyNumber1', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                if (angular.isUndefined(a_newText) || a_newText === '' || a_newText === null || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                else {
                    //可輸入負號、數字、小數點、小數點後1位
                    if (RegExp(/^(-?\d*(\.\d{0,1})?)$/).test(a_newText) && (!isNaN(l_f)) || a_newText === '-') {
                        //排除01，-01
                        if (((a_newText.length == 2) && (a_newText.substr(0, 1) == '0') && (a_newText.substr(1, 1) != '.')) || ((a_newText.length == 3) && (a_newText.substr(0, 1) == '-') && (a_newText.substr(1, 1) == '0') && (a_newText.substr(2, 1) != '.'))) {
                            ngModelCtrl.$setViewValue(l_old);
                            ngModelCtrl.$render();
                            return l_old;
                        } else
                            if (a_newText === '-') {
                                return null
                            }
                            else return a_newText;
                    } else {
                        ////console.log('nie');
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
        }
    }
})



//限制只可輸入數值-小數點2位（例:'123.02'）
//來源:http://plnkr.co/edit/xjx2dzVAJ0gM6j9Jbxrq?p=preview
.directive('onlyNumber2', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                if (angular.isUndefined(a_newText) || a_newText === '' || a_newText === null || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                else {
                    //可輸入負號、數字、小數點、小數點後3位
                    if (RegExp(/^(-?\d*(\.\d{0,3})?)$/).test(a_newText) && (!isNaN(l_f)) || a_newText === '-') {
                        //排除01，-01
                        if (((a_newText.length == 2) && (a_newText.substr(0, 1) == '0') && (a_newText.substr(1, 1) != '.')) || ((a_newText.length == 3) && (a_newText.substr(0, 1) == '-') && (a_newText.substr(1, 1) == '0') && (a_newText.substr(2, 1) != '.'))) {
                            ngModelCtrl.$setViewValue(l_old);
                            ngModelCtrl.$render();
                            return l_old;
                        } else
                            if (a_newText === '-') {
                                return null
                            }
                            else return a_newText;
                    } else {
                        ////console.log('nie');
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
        }
    }
})

//限制只可輸入數值-小數點3位（例:'123.02'）
//來源:http://plnkr.co/edit/xjx2dzVAJ0gM6j9Jbxrq?p=preview
.directive('onlyNumber3', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                if (angular.isUndefined(a_newText) || a_newText === '' || a_newText === null || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                else {
                    //可輸入負號、數字、小數點、小數點後3位
                    if (RegExp(/^(-?\d*(\.\d{0,3})?)$/).test(a_newText) && (!isNaN(l_f)) || a_newText === '-') {
                        //排除01，-01
                        if (((a_newText.length == 2) && (a_newText.substr(0, 1) == '0') && (a_newText.substr(1, 1) != '.')) || ((a_newText.length == 3) && (a_newText.substr(0, 1) == '-') && (a_newText.substr(1, 1) == '0') && (a_newText.substr(2, 1) != '.'))) {
                            ngModelCtrl.$setViewValue(l_old);
                            ngModelCtrl.$render();
                            return l_old;
                        } else
                            if (a_newText === '-') {
                                return null
                            }
                            else return a_newText;
                    } else {
                        ////console.log('nie');
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
        }
    }
})

//限制只可輸入數值-小數點2位（例:'123.02'）
//來源:http://plnkr.co/edit/xjx2dzVAJ0gM6j9Jbxrq?p=preview
.directive('onlyNumber4', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                if (angular.isUndefined(a_newText) || a_newText === '' || a_newText === null || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                else {
                    //可輸入負號、數字、小數點、小數點後4位
                    if (RegExp(/^(-?\d*(\.\d{0,4})?)$/).test(a_newText) && (!isNaN(l_f)) || a_newText === '-') {
                        //排除01，-01
                        if (((a_newText.length == 2) && (a_newText.substr(0, 1) == '0') && (a_newText.substr(1, 1) != '.')) || ((a_newText.length == 3) && (a_newText.substr(0, 1) == '-') && (a_newText.substr(1, 1) == '0') && (a_newText.substr(2, 1) != '.'))) {
                            ngModelCtrl.$setViewValue(l_old);
                            ngModelCtrl.$render();
                            return l_old;
                        } else
                            if (a_newText === '-') {
                                return null
                            }
                            else return a_newText;
                    } else {
                        ////console.log('nie');
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
        }
    }
})

//限制只可輸入整數(正、負整數)
.directive('onlyInteger', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                if (angular.isUndefined(a_newText) || a_newText === '' || a_newText === null || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                else {
                    //可輸入負號、數字、小數點0位
                    if (RegExp(/^(-?\d*?)$/).test(a_newText) && (!isNaN(l_f)) || a_newText === '' || a_newText === '-') {
                        //不可以輸入的內容..排除01，-01
                        if (((a_newText.length == 2) && (a_newText.substr(0, 1) == '0')) || ((a_newText.length == 3) && (a_newText.substr(0, 1) == '-') && (a_newText.substr(0, 2) == '0'))) {
                            ngModelCtrl.$setViewValue(l_old);
                            ngModelCtrl.$render();
                            return l_old;
                        }
                        else {
                            if (a_newText === '-') {
                                return null
                            }
                            else return a_newText;
                        }
                    } else {
                        ////console.log('nie');
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
        }
    }
})

//限制只可輸入正整數（例:'123'）
.directive('onlyPInteger', ['$filter', function ($filter) {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                if (angular.isUndefined(a_newText) || a_newText === '' || a_newText === null || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                else {
                    //可輸入數字、小數點0位
                    if (RegExp(/^(\d*?)$/).test(a_newText) && (!isNaN(l_f))) {
                        //不可以輸入的內容..排除01，-01
                        if (((a_newText.length == 2) && (a_newText.substr(0, 1) == '0')) || ((a_newText.length == 3) && (a_newText.substr(0, 1) == '-') && (a_newText.substr(0, 2) == '0')) || (a_newText == '-')) {
                            ngModelCtrl.$setViewValue(l_old);
                            ngModelCtrl.$render();
                            return l_old;
                        } else {
                            return a_newText;
                        }
                    } else {
                        ////console.log('nie');
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
            //顯示千分號1,234
            // ngModelCtrl.$formatters.push(function (a_text) {
            //Model -> View
            //     return $filter('number')(a_text, 0);
            // })
        }
    }
}])


//only-money = "true"只能輸入數字,"false" 可輸入任意文字 
.directive('onlyMoney', ['$filter', function ($filter) {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            //傳入newText，return value 給 model

            function l_fromUser(a_newText) {
                if (attrs.onlyMoney == "false" && isNaN(a_newText)) return a_newText;

                if (!a_newText || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                var l_old = ngModelCtrl.$modelValue;
                a_newText = a_newText.toString().replace(/[\,]/g, '');
                var l_f = parseFloat(a_newText);



                if ((RegExp(/^(-?\d*(\.\d{0,2})?)$/).test(a_newText) && !isNaN(l_f))) {
                    if (a_newText.substring(a_newText.length - 1, a_newText.length) == '.') {
                        var b = $filter('number')(a_newText);
                        el.val(b + '.');
                    } else {
                        var b = $filter('number')(a_newText);
                        el.val(b);
                    }

                    return l_f;

                } else {

                    var b = $filter('number')(l_old);
                    el.val(b);
                    ngModelCtrl.$setViewValue(b);
                    ngModelCtrl.$render();

                    return l_old;
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
            //顯示千分號1,234
            ngModelCtrl.$formatters.push(function (a_newText) {
                if (attrs.onlyMoney == "false" && isNaN(a_newText)) return a_newText;
                if (a_newText == "-") return "-";
                return $filter('number')(a_newText, 2);
            });
        }
    };
}])

//only-money-onblur = "true"只能輸入數字,"false" 可輸入任意文字
//only-money-int = "99" 整數位數
//only-money-dec = "2" 小數位數
//允許輸入null（例:only-money-nullable="true"）
.directive('onlyMoneyOnblur', ['$filter', function ($filter) {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');

            var intLength = '99';//整數位數
            var decLength = '0';//小數位數
            var nullable = false;//允許null
            if (!isNaN(attrs.onlyMoneyInt)) {
                intLength = attrs.onlyMoneyInt;
            }

            if (!isNaN(attrs.onlyMoneyDec)) {
                decLength = attrs.onlyMoneyDec;
            }

            if (attrs.onlyMoneyNullable == "true") {
                nullable = true;
            }

            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                if (nullable == true) {
                    if (a_newText == "" || a_newText == null) {
                        return null;
                    }
                }

                if (a_newText == "-") return 0;
                if (attrs.onlyMoneyOnblur == "false" && isNaN(a_newText)) return a_newText;
                if (!a_newText || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                //console.log(a_newText);
                var l_old = ngModelCtrl.$modelValue;
                a_newText = a_newText.toString().replace(/[\,]/g, '');
                var l_f = parseFloat(a_newText);

                var regexp = null;

                if (decLength == '0') {
                    regexp = new RegExp("^(-?\\d{0," + intLength + "}(\\d{0," + decLength + "})?)$");
                } else {
                    regexp = new RegExp("^(-?\\d{0," + intLength + "}(\\.\\d{0," + decLength + "})?)$");
                }

                if (regexp.test(a_newText) && !isNaN(l_f)) {
                    return l_f;
                } else {
                    //console.log(a_newText);
                    var countDecimals = 0;
                    if (l_old) countDecimals = Number(l_old).countDecimals();
                    var b = $filter('number')(l_old, countDecimals);
                    el.val(b);
                    ngModelCtrl.$setViewValue(b);
                    ngModelCtrl.$render();

                    return l_old;
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);

            ngModelCtrl.$formatters.push(function (a_newText) {
                if (nullable == true) {
                    if (a_newText == "" || a_newText == null) {
                        return null;
                    }
                }
                if (attrs.onlyMoney == "false" && isNaN(a_newText)) return a_newText;
                if (a_newText == "-") return "-";
                var countDecimals = 0;
                if (!isNaN(a_newText)) countDecimals = Number(a_newText).countDecimals();
                return $filter('number')(a_newText, countDecimals);
            });

            el.bind('blur', function () {
                var modelValue = ngModelCtrl.$modelValue;
                var viewValue = ngModelCtrl.$viewValue;
                if (nullable == true) {
                    if (viewValue == null) {
                        return;
                    }
                    if (viewValue == "") {
                        ngModelCtrl.$modelValue = null;
                        ngModelCtrl.$render();
                        return;
                    }
                }
                if (attrs.onlyMoneyOnblur == "false" && !RegExp(/^(-?\d*(\.\d{0,2})?)$/).test(viewValue)) return viewValue;
                ngModelCtrl.$modelValue = parseFloat(ngModelCtrl.$modelValue);
                if (viewValue == "-") return ngModelCtrl.$viewValue == '0';
                var countDecimals = 0;
                if (!isNaN(modelValue)) countDecimals = Number(modelValue).countDecimals();
                ngModelCtrl.$viewValue = $filter('number')(modelValue, countDecimals);
                ngModelCtrl.$modelValue = parseFloat(ngModelCtrl.$modelValue);
                ngModelCtrl.$render();
            });
        }
    };
}])

//限制只可輸入數值-整數a位小數點b位（例:only-number-float="a,b"）
//限制只可輸入數值-整數a位小數點b位且限制最大值c最小值d（例:only-number-float="a,b,c,d"）Validity:range
.directive('onlyNumberFloat', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            el.addClass('number');
            var intLength = '99';//最大整數位數
            var decLength = '2';//最大小數位數
            var maxNumber = '';
            var minNumber = '';
            var regexp = null;

            ngModelCtrl.$options = {
                allowInvalid: true,
                updateOnDefault: true
            };

            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                if (angular.isUndefined(a_newText) || a_newText === '' || a_newText === null || a_newText === '00') {
                    el.val('0');
                    ngModelCtrl.$setViewValue('0');
                    return 0;
                }
                else {
                    //可輸入負號、數字、小數點、小數點後4位
                    if (regexp.test(a_newText) && (!isNaN(l_f)) || a_newText === '-') {
                        //排除01，-01
                        if (((a_newText.length == 2) && (a_newText.substr(0, 1) == '0') && (a_newText.substr(1, 1) != '.')) || ((a_newText.length == 3) && (a_newText.substr(0, 1) == '-') && (a_newText.substr(1, 1) == '0') && (a_newText.substr(2, 1) != '.'))) {
                            ngModelCtrl.$setViewValue(l_old);
                            ngModelCtrl.$render();
                            return l_old;
                        } else
                            if (a_newText === '-') {
                                return null;
                            }
                            else {
                                return a_newText;
                            }
                    } else {
                        ////console.log('nie');
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }
            }
            
            
            attrs.$observe('onlyNumberFloat', function (param) {
                if (param) {
                    var arrayParam = attrs.onlyNumberFloat.split(',');
                    if (arrayParam.length == 2) {
                        if (!isNaN(arrayParam[0]) && !isNaN(arrayParam[1])) {
                            intLength = arrayParam[0];
                            decLength = arrayParam[1];
                        }
                    }

                    if (arrayParam.length == 4) {
                        if (!isNaN(arrayParam[0]) && !isNaN(arrayParam[1]) && !isNaN(arrayParam[2]) && !isNaN(arrayParam[3])) {
                            intLength = arrayParam[0];
                            decLength = arrayParam[1];
                            if (arrayParam[2] >= arrayParam[3]) {
                                maxNumber = Number(arrayParam[2]);
                                minNumber = Number(arrayParam[3]);
                            } else {
                                console.error("maxNumber 需大於等於 minNumber");
                            }
                        }
                    }
                }

                if (decLength == '0') {
                    regexp = new RegExp("^(-?\\d{0," + intLength + "}(\\d{0," + decLength + "})?)$");
                } else {
                    regexp = new RegExp("^(-?\\d{0," + intLength + "}(\\.\\d{0," + decLength + "})?)$");
                }

                ngModelCtrl.$validate();
            });

            ngModelCtrl.$validators.range = function (modelValue, viewValue) {
                if (maxNumber !== "" && minNumber !== "" && !isNaN(maxNumber) && !isNaN(minNumber)) {
                    if (Number(viewValue) > maxNumber || Number(viewValue) < minNumber) {
                        return false;
                    } else {
                        return true
                    }
                }
                return true;
            };

            ngModelCtrl.$parsers.push(l_fromUser);
        }
    };
})

//elm.bind('blur', function () {
//    ctrl.$viewValue = (ctrl.$modelValue / 100).toFixed(2);
//    ctrl.$render();
//});

//限制只可輸入數字字串（例:'0023'）
.directive('onlyIntegerStr', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var l_f = parseFloat(a_newText);
                //可輸入數字、小數點0位
                if (RegExp(/^(\d*?)$/).test(a_newText) && (!isNaN(l_f)) || a_newText === '') {
                    return a_newText;
                } else {
                    ////console.log('nie');
                    ngModelCtrl.$setViewValue(l_old);
                    ngModelCtrl.$render();
                    return l_old;
                }
            }
            ngModelCtrl.$parsers.push(l_fromUser);
        }
    }
})

//限制只可大寫字母(自動轉換)
.directive('onlyUpperCase', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModel) {
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_transText = a_newText.toUpperCase().replace(/ /g, '');
                if (l_transText != a_newText) {
                    ngModel.$setViewValue(l_transText);
                    ngModel.$render();
                }
                return l_transText;
            }
            ngModel.$parsers.push(l_fromUser);
        }
    }
})

//限制只可小寫字母(自動轉換)
.directive('onlyLowerCase', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModel) {
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_transText = a_newText.toLowerCase().replace(/ /g, '');
                if (l_transText != a_newText) {
                    ngModel.$setViewValue(l_transText);
                    ngModel.$render();
                }
                return l_transText;
            }
            ngModel.$parsers.push(l_fromUser);
        }
    }
})

//max-length="16" 限制長度
.directive('maxLength', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModel) {
            //傳入newText，return value 給 model
            var maxlength = Number(attrs.maxLength);
            function l_fromUser(a_newText) {

                if (a_newText) {
                    var l_old = ngModel.$modelValue;
                    var l_len = a_newText.length;
                    if (l_len > maxlength) {
                        ngModel.$setValidity('length', false);
                        ngModel.$setViewValue(l_old);
                        ngModel.$render();
                        return l_old;
                    }
                }
                ngModel.$setValidity('length', true);
                return a_newText;
            }
            ngModel.$parsers.push(l_fromUser);
        }
    }
})


//max-length="16" 只驗證 可輸入大於限制的長度
.directive('maxLength2', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModel) {
            //傳入newText，return value 給 model
            var maxlength = Number(attrs.maxLength2);
            function l_fromUser(a_newText) {
                if (a_newText) {
                    var l_old = ngModel.$modelValue;
                    var l_len = a_newText.length;
                    if (l_len > maxlength) {
                        ngModel.$setValidity('length', false);
                        return a_newText;
                    }
                }
                ngModel.$setValidity('length', true);
                return a_newText;

            }
            ngModel.$parsers.push(l_fromUser);
        }
    }
})

//only-receipt 只能輸入統一發票格式 可key"收據xxx"
.directive('onlyReceipt', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModel) {
            //傳入newText，return value 給 model

            var f = /^[a-zA-Z]{2}[0-9]{1}[0-9]*$/;

            function l_fromUser(a_newText) {
                if (a_newText) {
                    a_newText = a_newText.toUpperCase();
                    ngModel.$setViewValue(a_newText);
                    ngModel.$render();
                    if (a_newText.length >= 2) {
                        if (a_newText.substring(0, 2) == "收據") {
                            ngModel.$setValidity('receipt', true);
                            return a_newText;
                        } else if (a_newText.length != 10) {
                            ngModel.$setValidity('receipt', false);
                            return a_newText
                        }
                    }

                    if (f.test(a_newText)) {
                        ngModel.$setValidity('receipt', true);
                        return a_newText;
                    }

                    ngModel.$setValidity('receipt', false);
                    return a_newText;
                } else {

                    ngModel.$setValidity('receipt', true);
                    return a_newText;
                }

            }
            ngModel.$parsers.push(l_fromUser);
        }
    }
})

//限制只可輸入正整數（例:'七碼yyymmdd顯示yyy/mm/dd'）
.directive('onlyDateTw2', ['$filter', '$window', function ($filter, $window) {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, element, attrs, ngModel) {
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModel.$modelValue;
                var l_f = new String(a_newText);
                if (!l_f.length == 0) {

                    if (a_newText === '') {
                        ngModel.$setValidity('date', false);
                        return '';
                    }
                    else {
                        var v = new String(a_newText);
                        v = v.replace(/\//ig, '');
                        var Y, M, D, d_value, s_value;
                        if (v.length == 7) {/*1001215*/
                            Y = v.substring(0, 3) - 0 + 1911;
                            M = v.substring(3, 5) - 0 - 1;
                            D = v.substring(5, 7) - 0;
                            d_value = new Date(Y, M, D);
                        } else if (v.length == 6) {/*981215*/
                            Y = v.substring(0, 2) - 0 + 1911;
                            M = v.substring(2, 4) - 0 - 1;
                            D = v.substring(4, 6) - 0;
                            d_value = new Date(Y, M, D);
                        } else {
                            return "";
                        }

                        var d_value = new Date(d_value);
                        var year, mon, day;
                        year = d_value.getFullYear() - 1911;
                        mon = (d_value.getMonth().toString() - 0) < 9 ? "0" + (d_value.getMonth() - 0 + 1) : (d_value.getMonth() - 0 + 1);

                        day = (d_value.getDate().toString() - 0) < 10 ? "0" + (d_value.getDate() - 0) : (d_value.getDate() - 0);
                        s_value = year + "" + mon + "" + day;

                        ngModel.$setValidity('date', true);
                        return s_value;
                    }
                }
                else {
                    ngModel.$setValidity('date', true);
                    return '';
                }
            }
            ngModel.$parsers.push(l_fromUser);
            //顯示日期格式
            ngModel.$formatters.push(function toView(a_value) {
                //Model value -> View display text

                var v = new String(a_value);

                v = v.replace(/\//ig, '');
                var Y, M, D, d_value, s_value;
                if (v.length == 7) {/*1001215*/
                    Y = v.substring(0, 3) - 0 + 1911;
                    M = v.substring(3, 5) - 0 - 1;
                    D = v.substring(5, 7) - 0;
                    d_value = new Date(Y, M, D);
                } else if (v.length == 6) {/*981215*/
                    Y = v.substring(0, 2) - 0 + 1911;
                    M = v.substring(2, 4) - 0 - 1;
                    D = v.substring(4, 6) - 0;
                    d_value = new Date(Y, M, D);
                } else {
                    return "";
                }

                var year, mon, day;
                year = d_value.getFullYear() - 1911;
                mon = d_value.getMonth() < 9 ? "0" + (d_value.getMonth() - 0 + 1) : (d_value.getMonth() - 0 + 1);

                day = d_value.getDate() < 10 ? "0" + (d_value.getDate() - 0) : (d_value.getDate() - 0);
                s_value = year + "/" + mon + "/" + day;

                return s_value;
            })
        }
    }
}])

//限制只可輸入正整數（例:'七碼yyymmdd顯示yyy/mm/dd'）
.directive('onlyDateTw', ['$filter', '$window', function ($filter, $window) {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, element, attrs, ngModel) {
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModel.$modelValue;
                var l_f = a_newText;

                if (l_f.length !== 0) {
                    if (a_newText === '') {
                        ngModel.$setValidity('date', false);
                        ngModel.$setViewValue('');
                        ngModel.$render();
                        return '';
                    }
                    else {
                        var v = a_newText;
                        v = v.replace(/\//ig, '');
                        var Y, M, D, d_value, s_value;

                        if (v.length > 7) {
                            ngModel.$setViewValue(l_old);
                            return l_old;
                        }

                        if (v.length == 7) {/*1001215*/
                            if (parseInt(a_newText.substring(0, 1)) > 2) {
                                a_newText = "1" + a_newText.substring(1, v.length);
                                ngModel.$setViewValue(a_newText);
                                element.val(a_newText);
                                return a_newText;
                            }

                            Y = v.substring(0, 3) - 0 + 1911;
                            M = v.substring(3, 5) - 0 - 1;
                            D = v.substring(5, 7) - 0;
                            d_value = new Date(Y, M, D);
                        } else {
                            ngModel.$setValidity('date', false);

                            return "";
                        }

                        d_value = new Date(d_value);
                        var year, mon, day;
                        year = d_value.getFullYear() - 1911;
                        year = year < 100 ? "0" + year.toString() : year;
                        mon = (d_value.getMonth().toString() - 0) < 9 ? "0" + (d_value.getMonth() - 0 + 1) : (d_value.getMonth() - 0 + 1);

                        day = (d_value.getDate().toString() - 0) < 10 ? "0" + (d_value.getDate() - 0) : (d_value.getDate() - 0);
                        s_value = year + "" + mon + "" + day;
                        var t_value = year + "/" + mon + "/" + day;

                        ngModel.$setValidity('date', true);

                        if (v.length == 7) {
                            element.val(t_value);
                        }
                        return s_value;
                    }
                }
                else {
                    ngModel.$setValidity('date', true);

                    return '';
                }
            }
            ngModel.$parsers.push(l_fromUser);
            //顯示日期格式
            ngModel.$formatters.push(function (a_value) {
                //Model value -> View display text
                if (!a_value) return "";
                var v = a_value;

                v = v.replace(/\//ig, '');
                var Y, M, D, d_value, s_value;
                if (v.length == 7) {/*1001215*/
                    Y = v.substring(0, 3) - 0 + 1911;
                    M = v.substring(3, 5) - 0 - 1;
                    D = v.substring(5, 7) - 0;
                    d_value = new Date(Y, M, D);
                } else {
                    return "";
                }

                var year, mon, day;
                year = d_value.getFullYear() - 1911;
                year = year < 100 ? "0" + year.toString() : year;
                mon = d_value.getMonth() < 9 ? "0" + (d_value.getMonth() - 0 + 1) : (d_value.getMonth() - 0 + 1);

                day = d_value.getDate() < 10 ? "0" + (d_value.getDate() - 0) : (d_value.getDate() - 0);
                s_value = year + "/" + mon + "/" + day;

                return s_value;
            });
        }
    };
}])

//限制只可輸入正整數（例:'123'）預設為yyyy/MM/dd
//only-date-format="yyyy-MM-dd"
.directive('onlyDate', ['$filter', '$window', function($filter, $window) {
  return {
    restrict: 'A',
    require: 'ngModel',
    link: function(scope, element, attrs, ngModel) {
      var dateFormat = "yyyy/MM/dd";
      if (attrs.onlyDateFormat) {
        dateFormat = attrs.onlyDateFormat;
      }
      
      //傳入newText，return value 給 model
      function l_fromUser(a_newText) {
        var l_old = ngModel.$modelValue;
        var l_f = Date.parse(a_newText);

        if (a_newText) {
          var v = a_newText;
          v = v.replace(/\//ig, '');
          if(!isNaN(v)){
            if(v.length == 8){
              var yyyy = v.substring(0, 4) - 0 ;
              var MM = v.substring(4, 6) - 0 - 1;
              var dd = v.substring(6) - 0;
              var dateValue = new Date(yyyy, MM, dd);
			  var formatDate = ("0000"+ String(dateValue.getFullYear())).slice(-4) + "/" + ("0"+ String(dateValue.getMonth()+1)).slice(-2) + "/" + ("0" + String(dateValue.getDate())).slice(-2);
			  
			  ngModel.$setViewValue(formatDate);
              ngModel.$render();
              ngModel.$setValidity('date', true);
              
              return formatDate;
              //return dateValue.getFullYear() + "/" + (dateValue.getMonth()+1) + "/" + dateValue.getDate();
            }else{
              ngModel.$setValidity('date', false);
            }
            //return v;
          }else{
            ngModel.$setValidity('date', false);
            return l_old;
          }
        } else {
          ngModel.$setValidity('date', true);
          return null;
        }

      }
      ngModel.$parsers.push(l_fromUser);
      //顯示日期格式
      ngModel.$formatters.push(function(a_value) {
        //Model value -> View display text
        return $filter('date')(a_value, dateFormat);
      })
    }
  }
}])

//限制只可輸入正整數（例:'123'）
.directive('onlyDateTime', ['$filter', '$window', function ($filter, $window) {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, element, attrs, ngModel) {
            if (!element.attr('placeholder')) {
                element.attr("placeholder", "yyyy/MM/dd HH:mm:ss");
                //  $compile(element[0].form)(scope);
            }
            function l_fromUser(a_text) {
                var l_old = ngModel.$modelValue;
                var l_f = Date.parse(a_text);
                if (!isNaN(l_f) || a_text === '') {
                    ngModel.$setValidity('date', true);
                    if (a_text === '') {
                        return null
                    }
                    else {
                        var l_d = new Date(a_text);
                        return $filter('date')(l_d, "yyyy/MM/dd HH:mm:ss"); //dateToStr(l_d);
                    }
                }
                else {
                    ngModel.$setValidity('date', false);
                }
            }
            ngModel.$parsers.push(l_fromUser);
            //顯示日期格式
            ngModel.$formatters.push(function (a_text) {
                //Model -> View
                return $filter('date')(a_text, "yyyy/MM/dd HH:mm:ss");
            })
        }
    }
}])


//格式化日期
.directive('validDate', ['$filter', '$window', '$parse', '$timeout', function ($filter, $window, $parse, $timeout) {
    return {
        require: 'ngModel',
        link: function (scope, element, attrs, ngModel) {
            ngModel.$parsers.push(function (a_data) {
                //View -> Model
                return a_data
            })
            ngModel.$formatters.push(function (a_data) {
                //Model -> View
                return $filter('date')(a_data, "yyyy/MM/dd");
            })
            function l_validate(value) {
                var d = Date.parse(value);
                // it is a date
                if (isNaN(d)) { // d.valueOf() could also work
                    ngModel.$setValidity('valid', false);
                } else {
                    ngModel.$setValidity('valid', true);
                }
            }

            scope.$watch(function () {
                return ngModel.$viewValue;
            }, l_validate);
        }
    }
}])

//使日期input中的資料格式化
//在input中添加[required valid-date]屬性
.directive('validDate2', ['$filter', '$window', '$parse', '$timeout', function ($filter, $window, $parse, $timeout) {
    return {
        require: '?ngModel',
        restrict: 'A',
        compile: function () {
            var moment = $window.moment;
            var getter, setter;
            return function (scope, element, attrs, ngModel) {
                //Declaring the getter and setter
                getter = $parse(attrs.ngModel);
                setter = getter.assign;
                //Set the initial value to the View and the Model
                ngModel.$formatters.unshift(function (modelValue) {
                    if (!modelValue) return "";
                    var retVal = $filter('date')(modelValue, "yyyy/MM/dd");
                    setter(scope, retVal);
                    //console.log('Set initial View/Model value from: ' + modelValue + ' to ' + retVal);
                    return retVal;
                });

                // If the ngModel directive is used, then set the initial value and keep it in sync
                if (ngModel) {
                    element.on('blur', function (event) {
                        //var moment = $window.moment;
                        var date = moment($filter('date')(element.val(), "yyyy/MM/dd"));
                        // if the date entered is a valid date then save the value
                        if (date && moment(element.val(), "YYYY/MM/DD").isValid() && date <= moment() && date >= moment("1900/01/01")) {
                            element.css('background', 'white');
                            element[0].value = $filter('date')(date.toDate(), "yyyy/MM/dd");
                            //console.log('change value to ' + element.val());
                            var newValue = element.val();
                            scope.$apply(function () {
                                setter(scope, newValue);
                            });
                        } else { //show an error and clear the value
                            //console.log('INCORRECT VALUE ENTERED');
                            element.css('background', 'pink');
                            element[0].value = "";
                            scope.$apply(function () {
                                setter(scope, '');
                            });
                        }
                    });
                }
            };
        }
    };
}])

//民國7碼yyymmdd => yyy/mm/dd
.filter('twDateFilter', function () {
    return function (str) {
        if (str) {
            if (str.length == 7) {
                return str.substring(0, 3) + "/" + str.substring(3, 5) + "/" + str.substring(5, 7);
            } else if (str.length == 6) {
                return str.substring(0, 2) + "/" + str.substring(2, 4) + "/" + str.substring(4, 7);
            } else {
                return str;
            }
        } else {
            return str;
        }
    }
})




//在input日期下拉[Datepicker]
.directive('mydatepicker', ['$parse', function ($parse) {
    return {
        restrict: "E",
        replace: true,
        transclude: false,
        compile: function (element, attrs) {
            var modelAccessor = $parse(attrs.ngModel);

            var html = "<input type='text' id='" + attrs.id + "' >" +
               "</input>";

            var newElem = $(html);
            element.replaceWith(newElem);

            return function (scope, element, attrs, controller) {

                var processChange = function () {
                    var date = new Date(element.datepicker("getDate"));

                    scope.$apply(function (scope) {
                        // Change bound variable
                        modelAccessor.assign(scope, date);
                    });
                };

                element.datepicker({
                    inline: true,
                    onClose: processChange,
                    onSelect: processChange
                });

                scope.$watch(modelAccessor, function (val) {
                    var date = new Date(val);
                    element.datepicker("setDate", date);
                });

            };

        }
    };
}])

//將ngModel監聽事件改為blur
.directive('ngModelOnblur', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        priority: 1,//for 1.2.x
        link: function (scope, elm, attr, ngModelCtrl) {
            if (attr.type === 'radio' || attr.type === 'checkbox') return;
            elm.off('input keydown change');
            elm.bind('blur', function () {
                scope.$apply(function () {
                    ngModelCtrl.$setViewValue(elm.val());
                });
            });
            elm.bind("keydown keypress", function (event) {
                if (event.which === 13) {
                    scope.$apply(function () {
                        ngModelCtrl.$setViewValue(elm.val());
                    });
                }
            });
        }
    };
})

.directive('myQubtn', function () {
    return {
        restrict: 'E',
        replace: true,
        scope: true,
        //  transclude: true,
        template: '<span class="input-group-addon btn btn-info" ng-click="doQuModal()">' +
            '<span class="caret"></span> </span>'
        ,
        //compile: function (a_element, a_attrs) {
        //    var l_htmlText =
        //        '<span id="' + a_attrs.id + '" class="input-group-addon btn-info" ng-click="hi()">' +
        //        '<span class="caret"></span> </span>';
        //    a_element.replaceWith(l_htmlText);
        //},
        link: function (a_scope, a_element, a_attrs) {
            a_scope.doQuModal = function () { a_scope.$parent.doQuModal(a_attrs.id); }
        }
        //,
        //link: function (scope, a_element, a_attrs) {
        //    $compile(a_element.contents())(scope.$parent);
        //}
    };
})

/*
  app.directive('choices', function ($compile) {
      var tpl = '<ul class="abc" ng-repeat="choice in value">' +
        '  <li>' +
        '    {{ choice.name }}' +
        '    <span class="muted">' +
        '      ({{ choice.questions.length }} questions)' +
        '    </span>' +
        '' +
          '    <questions value="choice.questions" on-edit="onEdit({subQuestion: question})"></questions>'
      '  </li>' +
      '</ul>';

      return {
          restrict: 'E',
          terminal: true,
          scope: { value: '=', onEdit: '&' },
          template: tpl,
          link: function (scope, element, attrs) {
              $compile(element.contents())(scope.$new());
          }
      };
  });


  myMod.directive('myQubtn', function () {
      return {
          restrict: 'E',
          replace: true,
          scope: {
          stages: "="
          , at: "="  },
          compile: function(a_element, a_attrs)
          {
              var l_htmlText = 
                  '<span id="' + a_attrs.id + '" class="input-group-addon btn-info" ng-click="doQuModal(\'' + a_attrs.id + '\')">' +
                  '<span class="caret"></span> </span>';
              a_element.replaceWith($compile(l_htmlText));
              $compile($(element))(scope);
          }             
      };
  });
  */

.directive('formInput', function () {
    return {
        restrict: 'E',
        compile: function (element, attrs) {
            var type = attrs.type || 'text';
            var required = attrs.hasOwnProperty('required') ? "required='required'" : "";
            var htmlText = '<div class="control-group">' +
                '<label class="control-label" for="' + attrs.formId + '">' + attrs.label + '</label>' +
                    '<div class="controls">' +
                    '<input type="' + type + '" class="input-xlarge" id="' + attrs.formId + '" name="' + attrs.formId + '" ' + required + '>' +
                    '</div>' +
                '</div>';
            element.replaceWith(htmlText);
        }
    }
})

.directive('fileModel', ['$parse', function ($parse) {
    return {
        restrict: 'A',
        link: function (scope, element, attrs) {
            var model = $parse(attrs.fileModel);
            var modelSetter = model.assign;

            element.bind('change', function () {
                scope.$apply(function () {
                    modelSetter(scope, element[0].files[0]);
                });
            });
        }
    };
}])


.directive('categoryHeader', function () {
    function link(scope, element, attrs) {
        var gridId = scope.categoryHeader.$gridScope.gridId;
        element.addClass(gridId);
        // create cols as soon as $gridscope is avavilable
        // grids in tabs with lazy loading come later, so we need to 
        // setup a watcher
        scope.$watch('categoryHeader.$gridScope', function (gridScope, oldVal) {
            if (!gridScope) {
                return;
            }

            // setup listener for scroll events to sync categories with table
            var viewPort = scope.categoryHeader.$gridScope.domAccessProvider.grid.$viewport[0];
            var headerContainer = scope.categoryHeader.$gridScope.domAccessProvider.grid.$headerContainer[0];

            // watch out, this line usually works, but not always, because under certains conditions
            // headerContainer.clientHeight is 0
            // unclear how to fix this. a workaround is to set a constant value that equals your row height 
            scope.headerRowHeight = headerContainer.clientHeight;

            angular.element(viewPort).bind("scroll", function () {
                // copy total width to compensate scrollbar width
                $(element).find(".categoryHeaderScroller")
                  .width($(headerContainer).find(".ngHeaderScroller").width());
                $(element).find(".ngHeaderContainer")
                  .scrollLeft($(this).scrollLeft());
            });

            // setup listener for table changes to update categories                
            scope.categoryHeader.$gridScope.$on('ngGridEventColumns', function (event, reorderedColumns) {
                var gridId = scope.categoryHeader.$gridScope.gridId;
                createCategories(event, reorderedColumns, gridId);
            });
        });
        var createCategories = function (event, cols, gridId) {
            scope.categoryGridId = gridId;
            scope.categories = [];
            var lastDisplayName = "";
            var totalWidth = 0;
            var left = 0;
            angular.forEach(cols, function (col, key) {
                if (!col.visible) {
                    return;
                }
                totalWidth += col.width;
                var displayName = (typeof (col.colDef.categoryDisplayName) === "undefined") ?
                  "\u00A0" : col.colDef.categoryDisplayName;


                if (col.pinned) {
                    scope.categories.push({
                        displayName: lastDisplayName,
                        width: totalWidth - col.width,
                        left: left,
                        pinned: true,
                        colClass: col.colIndex()
                    });
                    left += (totalWidth - col.width);
                    totalWidth = col.width;
                } else if (displayName !== lastDisplayName) {
                    scope.categories.push({
                        displayName: lastDisplayName,
                        width: totalWidth - col.width,
                        left: left,
                        pinned: false,
                        colClass: ''
                    });
                    left += (totalWidth - col.width);
                    totalWidth = col.width;
                    lastDisplayName = displayName;
                }
            });
            if (totalWidth > 0) {
                scope.categories.push({
                    displayName: lastDisplayName,
                    width: totalWidth,
                    left: left
                });
            }
        };
        createCategories(null, scope.categoryHeader.$gridScope.columns, gridId);
    }
    return {
        scope: {
            categoryHeader: '='
        },
        restrict: 'EA',
        templateUrl: '/Scripts/ksijs/category_header.html',
        link: link
    };
})


//text-mask 文字遮罩 將4~7字轉為*號  text-mask-disabled =  "{Expressions}" if true關閉遮罩
.directive('textMask', [function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        Priority: 0,
        scope: {
            isDisabled: "=?textMaskDisabled"
        },
        link: function (scope, element, attrs, ngModel) {

            if (!scope.isDisabled) scope.isDisabled = false;

            scope.$watch("isDisabled", function (n, o) {
                var tmp = ngModel.$viewValue;
                if (n === true) {
                    element.val(tmp);
                } else {
                    element.val(toMask(tmp));
                }
            });

            function toMask(text) {
                if (text) {
                    switch (text.length) {
                        case 1:
                        case 2:
                        case 3:
                            return text;
                        case 4:
                            return text.substring(0, 3) + '*';
                        case 5:
                            return text.substring(0, 3) + '**';
                        case 6:
                            return text.substring(0, 3) + '***';
                        case 7:
                            return text.substring(0, 3) + '****';
                        case 8:
                            return text.substring(0, 3) + '*****';
                        case 9:
                            return text.substring(0, 3) + '*****' + text.substring(text.length - 1, text.length);
                        case 10:
                            return text.substring(0, 3) + '*****' + text.substring(text.length - 2, text.length);
                        default:
                            return text.substring(0, 3) + '*****' + text.substring(8, text.length);
                    }
                } else {
                    return '';
                }
            }

            ngModel.$$getOptions = {
                dobounce: { 'default': 500, 'blur': 0, '*': 1000 },
                updateOn: 'blur'
            };

            $(element).on('focus', function () {
                if (scope.isDisabled === false) {
                    element.val('');
                }
            });

            $(element).on('focusout', function () {
                var tmp = ngModel.$viewValue;
                ngModel.$commitViewValue();
                ngModel.$render();
                if (scope.isDisabled === true) {
                    element.val(tmp);
                } else {
                    element.val(toMask(tmp));
                }
            });

            //$(element).on('keyup', function (k) {
            //    console.log(k.keyCode);
            //    if (k.keyCode == 27) {
            //        ngModel.$rollbackViewValue();
            //        $(':focus').blur();
            //    }
            //});

            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModel.$modelValue;
                var l_f = a_newText;
                if (scope.isDisabled === true) {
                    element.val(a_newText);
                } else {
                    element.val(toMask(a_newText));
                }
                return a_newText;
            }
            ngModel.$parsers.push(l_fromUser);
            ngModel.$formatters.push(function (a_value) {
                //Model value -> View display text
                var result = "";
                if (scope.isDisabled === true) {
                    result = a_value;
                } else {
                    result = toMask(a_value);
                }
                return result;
            });
        }
    };
}])

.directive('selectOnFocus', function () {
    // Linker function
    return function (scope, element, attrs) {
        element.bind('focus', function () {
            this.select();
        });
    };
})

//限制只可輸入英數字與空白
.directive('onlyAlphanumeric', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, el, attrs, ngModelCtrl) {
            //傳入newText，return value 給 model
            function l_fromUser(a_newText) {
                var l_old = ngModelCtrl.$modelValue;
                var newTextNoSpace = a_newText.replace(/ /g, "");

                if (RegExp(/^\w*$/).test(newTextNoSpace)) {
                    if (newTextNoSpace != a_newText) {
                        ngModelCtrl.$setViewValue(newTextNoSpace);
                        ngModelCtrl.$render();
                        return newTextNoSpace;
                    } else {
                        return a_newText;
                    }
                } else {
                    ngModelCtrl.$setViewValue(l_old);
                    ngModelCtrl.$render();
                    return l_old;
                }
            }

            ngModelCtrl.$parsers.push(l_fromUser);
        }
    }
    })

    //限制只可輸入英文字與空白
    .directive('onlyAlphabet', function () {
        return {
            restrict: 'A',
            require: 'ngModel',
            link: function (scope, el, attrs, ngModelCtrl) {
                //傳入newText，return value 給 model
                function l_fromUser(a_newText) {
                    var l_old = ngModelCtrl.$modelValue;
                    if (RegExp(/^[a-zA-Z ]*$/).test(a_newText)) {
                        return a_newText;
                    } else {
                        ngModelCtrl.$setViewValue(l_old);
                        ngModelCtrl.$render();
                        return l_old;
                    }
                }

                ngModelCtrl.$parsers.push(l_fromUser);
            }
        }
    })

//限制日期輸入民國yyy/mm
.directive('onlyDateYyymm', function () {
    return {
        restrict: 'A',
        require: 'ngModel',
        link: function (scope, element, attrs, ngModel) {
            if (!element.attr('placeholder')) {
                element.attr("placeholder", "yyy/mm");
                //  $compile(element[0].form)(scope);
            }
            function l_fromUser(a_text) {
                ngModel.$setValidity('date', false);
                var l_old = ngModel.$modelValue;
                var newTextNoSpace = a_text.replace(/ /g, "");
                newTextNoSpace = newTextNoSpace.replace(/\//g, "");
                if (RegExp(/^[0-9]*$/).test(newTextNoSpace) && newTextNoSpace.length < 6) {
                    if (newTextNoSpace.length == 5 && !RegExp(/^[0-9]{3}[\/]{1}[0-9]{2}$/).test(a_text)) {
                        var yyy = newTextNoSpace.substring(0, 3);
                        var mm = newTextNoSpace.substring(3, 6);
                        if (Number(mm) > 12) {
                            mm = "12";
                        } else if (Number(mm) < 1) {
                            mm = "01";
                        }
                        var result = yyy + "/" + mm;
                        ngModel.$setViewValue(result);
                        ngModel.$render();
                        return yyy + mm;
                    } else if (RegExp(/^[0-9]{3}[\/]{1}[0-9]{2}$/).test(a_text)) {
                        var yyy = newTextNoSpace.substring(0, 3);
                        var mm = newTextNoSpace.substring(3, 6);
                        if (Number(mm) > 12 || Number(mm) < 1) {
                            if (Number(mm) > 12) {
                                mm = "12";
                            } else if (Number(mm) < 1) {
                                mm = "01";
                            }
                        }
                        var result = yyy + "/" + mm;
                        ngModel.$setViewValue(result);
                        ngModel.$render();
                        return yyy + mm;
                        ngModel.$setValidity('date', true);
                    }
                } else {
                    ngModel.$setViewValue(l_old);
                    ngModel.$render();
                    return l_old;
                }
                return '';
            }
            ngModel.$parsers.push(l_fromUser);

            //顯示日期格式
            ngModel.$formatters.push(function (a_value) {

                if (a_value) {
                    var value = a_value.toString();
                    if (value.length == 5) {
                        return value.substring(0, 3) + "/" + value.substring(3, 6);
                    }
                }
                return a_value;
            });
        }
    }
})

.directive('iframeOnload', [function () {
    return {
        scope: {
            callBack: '&iframeOnload'
        },
        link: function (scope, element, attrs) {
            element.on('load', function () {
                return scope.callBack();
            })
        }
    }
}]);

/*
* Ksijs Angularjs JavaScript Addon
* Enums
* 
* @版本:v1.0.0
* @更新日期:
* @說明:
*       列舉項目
*/

'use strict';

angular.module('ksijs.enums', []).
  factory('ksiEnum', [function () {
      var service = {
          status: { browse: 0, insert: 1, edit: 2, search: 3 },
          printType: { PREVIEW: 0, PDF: 1, XLS: 2, ODS: 3, DOC: 4, ODT: 5 },
          somethingelse: { abc: 1, def: 2 }
      };
      return service;
  }]);
/*
* Ksijs Angularjs JavaScript
*
* @版本:v1.0.0
* @更新日期:
* @說明:
*       模組的Angularjs流程
*       
*/

'use strict';
/// <reference path="ksijs-localized.js" />
//ngGrid Header 群組
/// <reference path="category_header.html" />

angular.module('ksijs', ['ngResource', 'ksijs.enums', 'ksijs.directive', 'ui.select', 'ngSanitize'])

    //資料Web Server 例︰http:/localhost/api/apiMKCCOM01/:action
    .factory('ksiServer', ['$resource', function ($resource) {
        return $resource('/api/:controller/:action', { action: 'Init' }, {
            'init': { method: 'GET', params: { action: 'Init' }, isArray: false },
            'search': {
                method: 'POST', params: { action: 'Search' }, isArray: false, headers: {
                    'MnuIdToken': mnuIdToken
                }
            },
            'edit': {
                method: 'POST', params: { action: 'edit' }, isArray: false, headers: {
                    'MnuIdToken': mnuIdToken
                }
            },
            'batchSave': { method: 'POST', params: { action: 'batchSave' }, isArray: false },
            'insert': {
                method: 'POST', params: { action: 'insert' }, isArray: false, headers: {
                    'MnuIdToken': mnuIdToken
                }
            },
            'delete': {
                method: 'POST', params: { action: 'delete' }, isArray: false, headers: {
                    'MnuIdToken': mnuIdToken
                }
            },
            'detail': { method: 'POST', params: { action: 'detail' }, isArray: false },
            'refreshOpData': { method: 'POST', params: { action: 'RefreshOpData' }, isArray: false },
            'getOpData': { method: 'POST', params: { action: 'OpData' }, isArray: false },
            'quOther': { method: 'POST', params: { action: 'quOther' }, isArray: false },
            'getOther': { method: 'POST', params: { action: 'getOther' }, isArray: false },
            'quUpdate': { method: 'POST', params: { action: 'quUpdate' }, isArray: false },
            'exportFile': { method: 'POST', params: { action: 'ExportFile' }, isArray: false },
            'expXLS': { method: 'POST', params: { action: 'ExpXLS' }, isArray: false },
            'expDetailXLS': { method: 'POST', params: { action: 'ExpDetailXLS' }, isArray: false },
            'print': { method: 'POST', params: { action: 'Print' }, isArray: false },
            'printed': { method: 'POST', params: { action: 'Printed' }, isArray: false },
            'getFile': { method: 'GET', params: { action: 'GetFile' }, isArray: false },
            'uploadFile': {
                method: 'POST', params: { controller: 'UpLoad', action: 'UploadFile' }, isArray: true, headers: {
                    'Content-Type': 'multipart/form-data'  //, enctype: 'multipart/form-data'
                }
            },
            'batchOK': { method: 'POST', params: { action: 'batchOK' }, isArray: false },
            'impMasterXLS': { method: 'POST', params: { action: 'impMasterXLS' }, isArray: false },
            'impDetailXLS': { method: 'POST', params: { action: 'impDetailXLS' }, isArray: false },
            'expDetailTemplate': { method: 'POST', params: { action: 'ExpDetailTemplate' }, isArray: false }
        });

    }])

    //
    .factory('ksiLib', ['ksiEnum', 'ksiServer', '$window', '$timeout', '$q', '$sce', '$compile', '$http', function (ksiEnum, ksiServer, $window, $timeout, $q, $sce, $compile, $http) {
        return {
            setStatus: function ($scope, a_status) {
                $scope.status = a_status;
                if (($scope.status == ksiEnum.status.insert) || ($scope.status == ksiEnum.status.edit)) {
                    $scope.isShowEditPanel = true;
                } else {
                    $scope.isShowEditPanel = false;
                    $scope.editRow = {};
                }
            },
            init: function ($scope, a_myLib) {
                //--初始化initializing
                //Data Server API 代碼 //例︰ apiMKCCOM01
                $scope.isShowErrorMessage = true; //是否顯示所有ex錯誤訊息
                $scope.progArea = "undefined" != typeof g_AREA && g_AREA ? g_AREA : "";
                $scope.progApi = 'api' + $scope.progNo;
                $scope.loading = true;
                $scope.isMobile = isMobileCheck();
                $scope.setStatus = function (a_status) {
                    $scope.status = a_status;
                    if (($scope.status == ksiEnum.status.insert) || ($scope.status == ksiEnum.status.edit)) {
                        $scope.isShowEditPanel = true;
                    } else {
                        $scope.isShowEditPanel = false;
                        $scope.editRow = {};
                    }
                }
                $scope.setStatus(ksiEnum.status.browse);
                $scope.details = [];
                $scope.detailsData = [];
                $scope.detailsData_old = [];
                $scope.detailsSelectedRows = [];
                $scope.masterData = [];
                $scope.masterData_old = [];
                $scope.searchData = [];
                $scope.searchData_old = [];
                $scope.opData = [];
                $scope.masterDelta = newDeltaRow();
                $scope.editRow = null;
                $scope.displayRow = [];//單純用來顯示的欄位
                $scope.number = '';
                $scope.isResetSearchDefaultValue = false;

                $scope.curRow = [];
                $scope.isShowEditPanel = false;
                $scope.isRead = !($scope.isShowEditPanel);
                $scope.oldValue = null;
                //記錄欄位舊值 ng-focus="setOldValue($event)"
                $scope.setOldValue = function (a_sender) {
                    $scope.oldValue = a_sender.target.value;
                }
                //記錄欄位舊值 ng-focus="setSelectOldValue(COL_FIELD)" 用於select時
                //若使用$event.target.value會是抓到element上的value(option的索引值)而非model value
                $scope.setSelectOldValue = function (a_oldvalue) {
                    $scope.oldValue = angular.copy(a_oldvalue);
                }
                //--事件
                $scope.goBack = function (e) {
                    $scope.ifDirtyAndGo(e, function () {
                        if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                        $scope.setStatus(ksiEnum.status.browse);
                        a_myLib.doClearDetail($scope);

                        if (!$scope.$$phase) {
                            $scope.$apply();
                        }
                    });
                }
                $scope.quModals = [];//定義子查詢視窗
                $scope.quModals.push({ sender: 'batchPrintSetting', url: '/SYS/SYSBPT010Q', isMultiSelect: false, isAutoSearch: false });            //批次列印設定視窗
                $scope.doShowSearchModal = function (e) {
                    $scope.ifDirtyAndGo(e, function () {
                        showSearchModal();
                        if ($scope.isResetSearchDefaultValue) resetSearchForm($scope);
                        if (!isMobileCheck()) {
                            setFocusFirst('S');
                        }
                        if (!$scope.$$phase) {
                            $scope.$apply();
                        }
                    });
                }
                $scope.onBtnSearchClick = function () { a_myLib.onBtnSearchClick($scope); }
                $scope.doInsert = function (e) { a_myLib.doInsert($scope, e); }
                $scope.doInsertBatch = function () { a_myLib.doInsertBatch($scope); }
                $scope.doCopy = function (e) { return a_myLib.doCopy($scope, e); }
                $scope.doBatchCopy = function () { return a_myLib.doBatchCopy($scope); }
                $scope.doEdit = function (a_row) { a_myLib.doEdit($scope, a_row); }
                $scope.doGoFirst = function (e) { a_myLib.doGoFirst($scope, e); }
                $scope.doGoPrior = function (e) { a_myLib.doGoPrior($scope, e); }
                $scope.doGoNext = function (e) { a_myLib.doGoNext($scope, e); }
                $scope.doGoLast = function (e) { a_myLib.doGoLast($scope, e); }
                $scope.doCancel = function (e) { a_myLib.doCancel($scope, e); }
                $scope.doSearch = function () { a_myLib.doSearch($scope); }
                $scope.doSave = function () { a_myLib.doSave($scope); }
                $scope.doBatchSave = function () { a_myLib.doBatchSave($scope); }
                $scope.doBatchOK = function () { a_myLib.doBatchOK($scope); }
                $scope.doDelete = function () { a_myLib.doDelete($scope); }
                $scope.doDelMultiRow = function () { a_myLib.doDelMultiRow($scope); } //主檔批次刪除 2018.05.16 add
                $scope.doInsDetailRow = function (a_index) { return a_myLib.doInsDetailRow($scope, a_index); }
                $scope.doDelMutiDetailRow = function (a_index) { a_myLib.doDelMutiDetailRow($scope, a_index); }
                $scope.doRefreshDetail = function (a_oldRow) { a_myLib.doRefreshDetail($scope, a_oldRow); }
                $scope.doClearDetail = function () { a_myLib.doClearDetail($scope); }
                $scope.doRefreshOpData = function (a_opNames) { a_myLib.doRefreshOpData($scope, a_opNames); }
                $scope.doGetOpData = function (a_opName, a_opParam, a_target) { return a_myLib.doGetOpData($scope, a_opName, a_opParam, a_target); }
                $scope.doQuOther = function (a_deltaQuOther) { return a_myLib.doQuOther($q, $scope, a_deltaQuOther, true); }
                $scope.doQuOtherNoLoading = function (a_deltaQuOther) { return a_myLib.doQuOther($q, $scope, a_deltaQuOther, false); }
                $scope.doQuOtherByUrl = function (a_url, a_deltaQuOther) { return a_myLib.doQuOtherByUrl($q, $scope, a_url, a_deltaQuOther); }
                $scope.doQuUpdate = function (a_deltaQuOther) { return a_myLib.doQuUpdate($q, $scope, a_deltaQuOther); }
                $scope.doExportFile = function () { return a_myLib.doExportFile($scope); }
                $scope.doExpXLS = function () { return a_myLib.doExpXLS($scope,'XLS'); }
                $scope.doExportODS = function () { return a_myLib.doExpXLS($scope,'ODS'); }
                $scope.doExpDetailXLS = function () { return a_myLib.doExpDetailXLS($scope); }
                $scope.doImpMasterXLS = function () { a_myLib.doImpMasterXLS($scope); }
                $scope.doImpDetailXLS = function (a_index) { a_myLib.doImpDetailXLS($scope, a_index); }
                $scope.doPrint = function (a_type, $event) { return a_myLib.doPrint($scope, a_type, $event); }
                $scope.doPrinted = function (a_isOK) { $("#print-alert").addClass('hide'); return a_myLib.doPrinted($scope, a_isOK); }
                $scope.doShowPrintOption = function ($event) { return a_myLib.doShowPrintOption($scope, $event); }
                $scope.clearSortInfo_D = function ($scope, a_grid) { a_myLib.clearSortInfo_D($scope, a_grid); }
                $scope.doQuModal = function (a_sender) { return a_myLib.doQuModal($scope, a_sender, null); }
                $scope.doQuModal_D = function (a_sender) { return a_myLib.doQuModal($scope, a_sender, this.$parent.row.entity); }

                //判斷是否按鍵為顯示
                $scope.isBtnShow = function (a_btnName) { return a_myLib.isBtnShow($scope, a_btnName); }
                //判斷是否欄位為唯讀
                $scope.isReadOnly = function (a_srcField) { return a_myLib.isReadOnly($scope, a_srcField); }
                //scrolled
                $scope.onScrolled = function (a_oldRow) { return a_myLib.onScrolled($scope, a_oldRow); }
                //判斷grid cell是否有error
                $scope.isCellError = function (obj_na, type) { return a_myLib.isCellError(obj_na, type); }
                //判斷grid cell是否有日期error
                $scope.isCellError_Date = function (obj_na) { return a_myLib.isCellError_Date(obj_na); }
                //判斷是否為必須輸入
                $scope.isRequiredClass = function (a_srcField) {
                    if ($scope.isRequired(a_srcField)) return 'required-label';
                    else return '';
                }
                //判斷是否為必須輸入
                $scope.isRequired = function (a_srcField) { return a_myLib.isRequired($scope, a_srcField); }
                $scope.isRequired_D = function (a_gridId, a_Row, a_srcField) { return a_myLib.isRequired_D($scope, a_gridId, a_Row, a_srcField); }
                $scope.isRequired_D2 = function (detail, a_srcField) { return a_myLib.isRequired_D2(detail, a_srcField); }
                $scope.isReadOnly_D = function (a_gridId, a_Row, a_srcField) { return a_myLib.isReadOnly_D($scope, a_gridId, a_Row, a_srcField); }
                $scope.isReadOnly_D2 = function (detail, a_srcField) { return a_myLib.isReadOnly_D2(detail, null, a_srcField); }
                $scope.isReadOnly_D3 = function (detail, a_srcField) { return a_myLib.isReadOnly_D3($scope, detail, a_srcField); }
                $scope.scroll2Row = function (a_grid) { return a_myLib.scroll2Row(a_grid); }
                $scope.clearSortInfo = function () { return a_myLib.clearSortInfo($scope); }
                $scope.gridDblClickHandler = function (a_row, $event) { return a_myLib.gridDblClickHandler($scope, a_row, $event); }
                $scope.doRemoveRow = function ($event) { return a_myLib.doRemoveRow($scope, $event, this); }
                $scope.doRemoveRowBatch = function ($event) { return a_myLib.doRemoveRowBatch($scope, $event, this); }
                $scope.doCopyRow = function ($event) { return a_myLib.doCopyRow($scope, $event, this); }
                $scope.selectByRowId = function (a_DataSrc, a_rowId) { return a_myLib.selectByRowId($scope, a_DataSrc, a_rowId); }
                $scope.setGridUI = function (a_grid, a_isMultiSelect) { return a_myLib.setGridUI(a_grid, a_isMultiSelect); }
                $scope.setGridMasterUI = function () { return a_myLib.setGridMasterUI($scope); }
                $scope.doGetRow = function ($event) { return a_myLib.doGetRow($scope, $event, this); }
                $scope.doGetRow_dblClick = function (a_row) { return a_myLib.doGetRow_dblClick($scope, a_row); }
                $scope.doGetMultiRow = function ($event) { return a_myLib.doGetMultiRow($scope, $event); }
                $scope.doModalClose = function ($event) { return a_myLib.doModalClose($scope, $event); }//1050201新增M檔被Modal開啟時,離開事件
                $scope.onCellSelectChanged = function ($event, a_gridId, a_Row, a_srcField) { return a_myLib.onCellSelectChanged($scope, $event, a_gridId, a_Row, a_srcField); }
                $scope.doUpload = function () { return a_myLib.doUpload($scope); }
                $scope.doMasterUpload = function () { return a_myLib.doMasterUpload($scope); }
                $scope.doDetailUpload = function (a_index) { return a_myLib.doDetailUpload($scope, a_index); }
                $scope.doExpDetailTemplate = function (a_index) { return a_myLib.doExpDetailTemplate($scope, a_index); }
                $scope.scroll2EndRow = function (a_grid, a_isFocus) { return a_myLib.scroll2EndRow(a_grid, a_isFocus); }
                $scope.doClearMaster = function () { a_myLib.doClearMaster($scope); }
                $scope.cell_DateClick = function (a_row, e) {
                    a_row.toggleSelected(e);
                    angular.element(e.target).datepicker().datepicker('show');
                }
                $scope.rebuildMasterGrid = function () { a_myLib.doRebuildMasterGrid($scope); }
                $scope.rebuildDetailGrids = function () { a_myLib.doRebuildDetailGrids($scope); }
                //test onBlur
                $scope.onBlurGridCell = function (a_grid, a_row_Entity, a_col_Name, e) { a_myLib.onBlurGridCell($scope, a_grid, a_row_Entity, a_col_Name, e); }
                $scope.onChangeGridCell = function (a_grid, a_row_Entity, a_col_Name, a_value) { a_myLib.onChangeGridCell($scope, a_grid, a_row_Entity, a_col_Name, a_value); }
                $scope.openManualModal = function () { a_myLib.openManualModal($scope); }
                $scope.doCloseModal = function ($event) { return a_myLib.doCloseModal($scope, $event); }
                //多國語系
                $scope.i18n = function (a_obj, a_TW_NA) { return a_myLib.i18n($scope, a_obj, a_TW_NA); }
                $scope.setI18nGrid = function (a_lang) { return a_myLib.setI18nGrid($scope, a_lang); }

                //判斷畫面是否有被異動
                //ifDirtyAndGo(event,繼續執行function,參數)
                //參數: { title : '詢問訊息'}
                $scope.ifDirtyAndGo = function (e, callback, option) {
                    var l_masterForm = $('form[name=masterForm]');
                    //警告是否存檔
                    if (e != null && l_masterForm.hasClass('ng-dirty')) {

                        var title = ksijsLocalized.angular.ifDirtyAndGoMsg;/*〔資料已修改〕尚未儲存！仍要繼續嗎？*/

                        if (option) {
                            if (option.title) {
                                title = option.title;
                            }
                        }

                        swal({
                            title: title,
                            type: 'info',
                            showCloseButton: true,
                            showCancelButton: true
                        }).then(function () {
                            e.stopImmediatePropagation();
                            e.preventDefault();
                            callback();
                        }, function () { });
                    } else {
                        callback();
                    }
                };

                $scope.doInitReady = function () { };
                //--以上為function libs -----------------------------------------------------------------------

                //--QuModal -----------------------------------------------------------------------------------
                //判斷是否來自於quModal子查詢--------------------------------------
                //1.非來自於quModal子查詢
                if (isNull(window.parent.scope)) {
                    $scope.isQuModal = false;
                    $scope.isMultiSelect = false;
                }
                //2.來自於quModal子查詢
                else {
                    $scope.mScope = window.parent.scope; //主視窗Scope
                    $scope.mScopeData = $scope.mScope.quModalData; //mScope傳給子查詢的資料
                    $scope.isQuModal = true;//是子查詢
                    $scope.isMultiSelect = $scope.mScope.quModalData.isMultiSelect;//是否複選
                    window.parent.quModalScope($scope);//回傳scope給window.parent
                }
                //--end QuModal-----------------------------------------------------------------------

                //--ng-Grid -----------------------------------------------------------------------
                $scope.filterOptions = {
                    filterText: "",
                    useExternalFilter: true
                };
                $scope.totalServerItems = 0;
                $scope.pagingOptions = {
                    pageSizes: ['30', '50', '100', '150', '300'],
                    pageSize: '150',
                    currentPage: 1
                };
                $scope.sortInfo = { fields: [], columns: [], directions: [] };

                //ngGridEventData
                $scope.watch_ngGridEventData = $scope.$on("ngGridEventData", function (ev, a_gridId) {
                    var l_gridId = $scope.gridMaster.ngGrid.gridId;
                    if (l_gridId != a_gridId) return;
                    //clear selected
                    $scope.gridMaster.selectAll(false);
                    //2015.03.23 Allen 增加單選時,才預設選取第一行
                    if ($scope.isMultiSelect == false) {
                        if ($scope.gridMaster.ngGrid.data.length > 0) {
                            //預設Select第1筆
                            if ($scope.curRowId == 0)
                                $scope.gridMaster.selectRow(0, true);
                            else
                                $scope.selectByRowId($scope.gridMaster.ngGrid.data, $scope.curRowId);
                            //Scroll to selected item
                            $scope.scroll2Row($scope.gridMaster);
                        }
                    }
                });

                //ngPanelGridEventData
                $scope.watch_ngGridEventData = $scope.$on("ngGridEventData", function (ev, a_gridId) {
                    if ($scope.panelGridMaster != null) {
                        var l_gridId = $scope.panelGridMaster.ngGrid.gridId;
                        if (l_gridId != a_gridId) return;
                        //clear selected
                        $scope.panelGridMaster.selectAll(false);
                        if ($scope.panelGridMaster.ngGrid.data.length > 0) {
                            //預設Select第1筆
                            if ($scope.curRowId == 0)
                                $scope.panelGridMaster.selectRow(0, true);
                            else
                                $scope.selectByRowId($scope.panelGridMaster.ngGrid.data, $scope.curRowId);
                            //Scroll to selected item
                            $scope.scroll2Row($scope.panelGridMaster);
                        }
                    }
                });

                //ngGridEventData Details
                $scope.watch_ngGridEventData_D = $scope.$on("ngGridEventData", function (ev, a_gridId) {
                    var l_gridId = $scope.gridMaster.ngGrid.gridId;
                    if (l_gridId == a_gridId) return;
                    //找到gridDetail
                    var l_gridDetail = a_myLib.findGridDetail($scope, a_gridId);
                    if (l_gridDetail == null) return;
                    var l_gridIndex = a_myLib.findGridDetailIndex($scope, a_gridId);
                    //clear selected
                    l_gridDetail.selectAll(false);
                    if (l_gridDetail.ngGrid.data.length > 0) {
                        //預設Select第1筆
                        if ($scope.curRowId_D[l_gridIndex] == 0) {
                            l_gridDetail.selectRow(0, true);
                            //Scroll to selected item
                            $scope.scroll2Row(l_gridDetail);
                            //使不選取（目的為了Focus及捲動）
                            l_gridDetail.selectRow(0, false);
                            //Focus到第一個Cell
                            //a_myLib.setFocusRowFirst(l_gridDetail, 0);
                        }
                        else {
                            a_myLib.selectByRowId_D($scope, l_gridDetail.ngGrid.data, $scope.curRowId_D[l_gridIndex], l_gridDetail);
                            //Scroll to selected item
                            //使不選取（目的為了Focus及捲動）
                            a_myLib.disSelectByRowId_D($scope, l_gridDetail.ngGrid.data, $scope.curRowId_D[l_gridIndex], l_gridDetail);
                            //若是最後一筆，
                            var l_index = indexOfRowId($scope.curRowId_D[l_gridIndex], l_gridDetail.ngGrid.data)
                            var l_indexMap = l_gridDetail.ngGrid.rowMap[l_index];
                            //Scroll to End item
                            if (l_indexMap == l_gridDetail.ngGrid.data.length - 1) {
                                //Focus到最後1個Row的第一個Cell
                                $scope.scroll2EndRow(l_gridDetail, false);
                            }
                            else {
                                //Scroll to selected item
                                $scope.scroll2Row(l_gridDetail);
                            }
                        }

                    }
                });

                //MasterGrid資料載入事件
                $scope.$on("ngGridEventData", function (ev, a_gridId) {
                    //不勾選
                    var l_gridId = $scope.gridMaster.ngGrid.gridId;
                    if (l_gridId != a_gridId) return;
                    unCheckGridAllSelected(l_gridId);
                    //Grid資料載入後事件
                    $scope.$broadcast('ngGridEventDataed', a_gridId);
                });

                //Grid Cell離開事件，同onBlur,  因取newValue有問題，故廢棄
                //因為寫在onBlur事件，故ng-gird大量資料時onBlur取用newValue有問題，建議使用watch
                $scope.$on('ngGridEventEndCellEdit', function (e) {
                    return a_myLib.onNgGridEventEndCellEdit($scope, e);
                });

                //分頁查詢
                $scope.watch_pagingOptions = $scope.$watch('pagingOptions', function (newVal, oldVal) {
                    if (newVal.pageSize !== oldVal.pageSize) {
                        $scope.searchData.pageSize = newVal.pageSize;
                        //一律移到第一頁
                        if ($scope.pagingOptions.currentPage != 1) {
                            $scope.pagingOptions.currentPage = 1;
                        }
                        else $scope.doSearch();
                    } else if (newVal.currentPage !== oldVal.currentPage) {
                        if (isNull($scope.gridMaster.ngGrid.data)) return;
                        $scope.searchData.currentPage = newVal.currentPage;
                        $scope.doSearch();
                        //$scope.getPagedDataAsync($scope.pagingOptions.pageSize, $scope.pagingOptions.currentPage);
                    }
                }, true);

                //排序欄位異動
                $scope.watch_sortInfo = $scope.$watch('sortInfo', function (newVal, oldVal) {
                    if ((newVal !== oldVal) || (newVal !== null)) {
                        $scope.searchData.sortFields = newVal.fields;
                        $scope.searchData.sortDirections = newVal.directions;
                        if (isNull($scope.gridMaster.ngGrid)) return;
                        if (isNull($scope.gridMaster.ngGrid.data)) return;
                        if ($scope.gridMaster.ngGrid.data.length == 0) return;
                        if (newVal.fields.length == 0) return;
                        //一律移到第一頁
                        if ($scope.pagingOptions.currentPage != 1) {
                            $scope.pagingOptions.currentPage = 1;
                        }
                        else $scope.doSearch();
                    }
                }, true);

                $scope.$on("quModalInited", function (e, a_arg) {
                    if ((!isNull($scope.gridMaster)) && (!isNull($scope.gridMaster.ngGrid))) {
                        //不勾選
                        var l_gridId = $scope.gridMaster.ngGrid.gridId;
                        unCheckGridAllSelected(l_gridId);
                    }
                })

                $scope.curRowId = 0;
                $scope.curRowId_D = [];
                $scope.nearRowId = 0;//curRow的鄰近一筆

                $scope.gridMasterData = [];
                //刷新GridData及設定Grid的SelectRow
                $scope.refreshGridData = function (a_rowId) {
                    $scope.gridMasterData = [];
                    angular.forEach($scope.masterData, function (a_row) {
                        $scope.gridMasterData.push(a_row);
                    })
                    $scope.curRowId = a_rowId;
                };
                //$scope.csvOpts = { columnOverrides: { obj: function (o) { return o.a + '|' + o.b; } } };
                $scope.csvOpts = {};
                $scope.gridMaster = {
                    data: 'gridMasterData',
                    rowHeight: 46,
                    dblClickFn: $scope.gridDblClickHandler,
                    // plugins: [ngGridDoubleClick, new ngGridCsvExportPlugin($scope.csvOpts)],
                    plugins: [ngGridDoubleClick],
                    //plugins: [ngGridDoubleClick, new ngGridCsvExportPlugin($scope.csvOpts, $http, $window, $compile, $filter)],
                    selectedItems: $scope.curRow,
                    multiSelect: false,
                    enableColumnResize: true,
                    enableCellSelection: true,
                    enableHighlighting: true,
                    // showFilter: true,
                    // showColumnMenu: true,
                    //columnDefs: [{ field: 'COMM_NO', displayName: '類別代碼' }, { field: 'COMM_NA', displayName: '類別中文' }],
                    enablePaging: true,
                    showFooter: true,
                    enablePinning: true,
                    totalServerItems: 'totalServerItems',
                    pagingOptions: $scope.pagingOptions,
                    //filterOptions: $scope.filterOptions,
                    sortInfo: $scope.sortInfo,
                    useExternalSorting: true,//server site sorting
                    i18n: ksijsLocalized.public.language.toLowerCase(),
                    footerRowHeight: 50,
                    menuTemplate: getMenuTemplate(),
                    checkboxHeaderTemplate: getCheckboxHeaderTemplate(),
                    checkboxCellTemplate: getCheckboxCellTemplate()
                };

                //
                //--以下為panelMasterGrid init--------------------------------------------------------------------------
                //定義明細Grid內容
                $scope.panelMasterGrid = {
                    data: 'gridMasterData',
                    multiSelect: false,
                    enableColumnResize: true,
                    showSelectionCheckbox: false,
                    selectWithCheckboxOnly: false,
                    enablePinning: true,
                    pinSelectionCheckbox: true,
                    i18n: ksijsLocalized.public.language.toLowerCase(),
                    selectedItems: $scope.curRow,
                    enableCellSelection: true,
                    enableHighlighting: true,
                    sortInfo: $scope.sortInfo,
                    useExternalSorting: true,//server site sorting
                    //enableCellEdit:true,
                    columnDefs: []
                };

                //--end panelMasterGrid init--------------------------------------------------------------------------


                //
                //--以下為Detail init--------------------------------------------------------------------------
                //定義明細Grid內容
                $scope.gridDetails = [];
                $scope.detailsSelected = [];
                $scope.sortInfo_D = [];
                //刷新GridData及設定Grid的SelectRow
                $scope.addDetail = function (a_Select, a_Copy, a_Del) {
                    var l_cnt = $scope.gridDetails.length;
                    var l_Arr = [];
                    $scope.detailsSelected.push(l_Arr);
                    $scope.sortInfo_D.push({ fields: [], columns: [], directions: [] });
                    var l_gridDetail = {
                        data: 'detailsData[' + l_cnt.toString() + ']',
                        rowHeight: 46,
                        dataIndex: l_cnt.toString(),
                        multiSelect: nvl(a_Select, true),
                        enableColumnResize: true,
                        showSelectionCheckbox: nvl(a_Select, true),
                        selectWithCheckboxOnly: nvl(a_Select, true),
                        enablePinning: true,
                        pinSelectionCheckbox: true,
                        i18n: ksijsLocalized.public.language.toLowerCase(),
                        selectedItems: $scope.detailsSelected[l_cnt],
                        enableCellSelection: false,
                        enableHighlighting: true,
                        sortInfo: $scope.sortInfo_D[l_cnt],
                        //enableCellEdit:true,
                        columnDefs: [],
                        menuTemplate: getMenuTemplate(),
                        checkboxHeaderTemplate: getCheckboxHeaderTemplate(),
                        checkboxCellTemplate: getCheckboxCellTemplate(),
                        disableColumnVirture: true,//關閉欄位虛擬化
                        //virtualizationThreshold: 100,
                    }
                    if (nvl(a_Copy, true)) {
                        var title = ksijsLocalized.angular.detailGridCopy;/*複*/
                        l_gridDetail.columnDefs.push({ field: "", displayName: title, width: '26px', pinnable: false, pinned: true, sortable: false, resizable: false, groupable: false, cellTemplate: getCellTemplate_CopyRow() })
                    }
                    if (nvl(a_Del, true)) {
                        var title = ksijsLocalized.angular.detailGridDelete;/*刪*/
                        l_gridDetail.columnDefs.push({ field: "", displayName: title, width: '26px', pinnable: false, pinned: true, sortable: false, resizable: false, groupable: false, cellTemplate: getCellTemplate_RemoveRow() })
                    }
                    $scope.gridDetails.push(l_gridDetail);
                    return l_gridDetail;
                    //  $scope.gridDetails[0].columnDefs = [{ field: "", displayName: "刪", width: '24px', cellTemplate: getCellTemplate_RemoveRow() }];
                };
                //--end Detail init--------------------------------------------------------------------------

                //--以下為 $scope.$watch--------------------------------------------------------------------------
                //RebuildGrid，以避免Grid顯示問題
                $scope.$watch('isShowEditPanel', function (a_newValue, a_oldValue) {
                    if (a_newValue == false) {
                        $timeout(
                            //gridMaster RebuildGrid
                            function () {
                                if ($scope.gridMaster.$gridServices)
                                    $scope.gridMaster.$gridServices.DomUtilityService.RebuildGrid($scope.gridMaster.$gridScope, $scope.gridMaster.ngGrid);

                                //Scroll to selected item
                                $scope.scroll2Row($scope.gridMaster);
                            }, 100);
                    }
                    else {
                        $timeout(
                            //gridDetails RebuildGrid
                            function () {
                                for (var i = 0; i < $scope.gridDetails.length; i++) {
                                    if ($scope.gridDetails[i].ngGrid) {
                                        if ($scope.gridDetails[i].$gridServices)
                                            $scope.gridDetails[i].$gridServices.DomUtilityService.RebuildGrid($scope.gridDetails[i].$gridScope, $scope.gridDetails[i].ngGrid);
                                        //datepickerIni();
                                        var l_gridId = $scope.gridDetails[i].ngGrid.gridId;
                                        unCheckGridAllSelected(l_gridId);
                                    }
                                }
                            }, 100);

                    }
                });
                //將spinner 啟動或停止
                $scope.$watch('loading', function (a_newValue, a_oldValue) {
                    if (isEmpty(a_newValue)) return;
                    //active spinner
                    if (a_newValue == true) {
                        //將.loading-image增加spinner
                        var l_objs = document.querySelectorAll('.loading-image');
                        var i;
                        for (i = 0; i < l_objs.length; i++) {
                            var l_obj = angular.element(l_objs[i]);
                            var l_spinner = newSpinner(l_obj);
                            $scope.spinners.push(l_spinner);
                        }
                    }
                    //stop spinner
                    if (a_newValue == false) {
                        var i = 0;
                        for (i = 0; i < $scope.spinners.length; i++) {
                            var l_obj = $scope.spinners[i];
                            l_obj.stop();
                        }
                        $scope.spinners = [];
                    }
                });

                //動態加入離開程式提醒事件
                //$scope.$watch('masterForm.$dirty', function (a_newValue, a_oldValue) {
                //    if ($window._Layout != '_M') {
                //        return;
                //    }
                //    if (a_newValue == false) {
                //        $window.onbeforeunload = null;
                //    }
                //    else {
                //        $window.onbeforeunload = e_OnBeforeUnLoad;
                //    }
                //});
                //--end: ng-Grid ---------------------------------------------

                //--以下為 (document).ready--------------------------------------------------------------------------
                $scope.spinners = [];
                angular.element(document).ready(function () {


                    //--將loading loading-image div 加入 panelGridDetail --------------------------------------
                    var l_loading = angular.element("<div class=\"loading\" ng-show=\"loading\"></div>");
                    var i = 0;
                    for (i = 0; i < 7; i++) {
                        var l_d = document.getElementById('panelGridDetail' + i.toString());
                        if (isNull(l_d)) continue;
                        var l_d0 = angular.element(l_d);
                        l_d0.css('position', 'relative');
                        if (!isNull(l_d0)) {
                            l_d0.append(l_loading);
                            // loading_image
                            var l_loading_image = angular.element("<div class=\"loading-image\" ng-show=\"loading\" ></div>");
                            //將spinner加入loading-image
                            var l_spinner = newSpinner(l_loading_image);
                            $scope.spinners.push(l_spinner);
                            l_d0.append(l_loading_image);
                            $compile(l_loading)($scope);
                            $compile(l_loading_image)($scope);
                        }
                    }

                    if ($window._Layout != '_M') {
                        if ($('#tabMaster').length > 0) {
                            $('#tabMaster a:first').tab('show');
                        }
                    }
                });

                //多國語系-取得多語系設定檔
                //--i18n --------------------------------------------------------------------
                $scope.$on("inited", function () {
                    $scope.master.searchData.i18n = getLang(); //searchData參數i18n
                    $scope.searchData_old.i18n = getLang(); //searchData參數i18n
                    if (!$scope.master.isI18n) return;
                    var l_delta = newDeltaQuOther();
                    l_delta.name = "DICDATA";     //指定那一個查詢
                    l_delta.oldRow.LANG = getLang(); //查詢參數GOO_NO的值
                    l_delta.oldRow.PROG_NO = $scope.progNo; //查詢參數PROG_NO的值
                    l_delta.oldRow.PROG_ID = nvl($window._Prog_Id, '0'); //查詢參數PROG_ID的值
                    $scope.doQuOtherByUrl('apiIndex', l_delta).then(function (a_result) {
                        // success
                        $scope.dicDATA = a_result.DICDATA;
                        console.log('dicDATA=' + parseInt($scope.dicDATA.length));
                        var l_lang = getLang();
                        //console.log(l_lang);
                        $scope.setI18nGrid(l_lang);
                    });
                });


                //--initing -----------------------------------------------------------------
                $scope.$broadcast('initing', null);

                //--以下放initing之後 ---------------------------------------------------------

                /*設定ResizeOption
                可在$scope.resizeOption設定參數
                enable : true 啟用自動大小
                paddingBottomPx : 底部留白高度 
                範例:
                $scope.resizeOption = {
                    enable:false,
                    paddingBottomPx:300
                }*/
                $scope._defaultResizeOption = {
                    enable: true,
                    paddingBottomPx: 150
                };

                if (window._Layout == "_MS") {
                    /*預設 _MS 版型不啟用自動大小*/
                    $scope._defaultResizeOption.enable = false;
                    /* 單點查詢 */
                    $scope.gridMaster.beforeSelectionChange = function (row, e) {
                        if (typeof e == 'boolean') {
                            return true;
                        }
                        if (row && row.entity) {
                            var a_row = row.entity;
                            $scope.ifDirtyAndGo(e, function () {
                                if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }

                                if (nvl($window._Layout, 'M') == '_Q') return;
                                if ($scope.gridMaster.ngGrid.data.length <= 0) return;
                                $scope.doEdit(a_row);

                                var l_row = $scope.editRow;
                                var l_rowId = l_row["ROWSEQ"];
                                var l_index = indexOfRowId(l_rowId, $scope.masterData);

                                $scope.gridMaster.selectItem(l_index, true);
                                if ($scope.panelGridMaster != null) {
                                    $scope.panelGridMaster.selectItem(l_index, true);
                                }

                                if (!$scope.$$phase) {
                                    $scope.$apply();
                                }
                            });
                        }
                        return false;
                    }
                }

                //--放在inited最後面----------------------------------------------------------------------------------------
                //--初始化資料initializing ----取得程式初始設定，放入Master物件(傳入參數)//Resource.action([parameters], [success], [error])
                //--執行../api/apiM/init
                ksiServer.init({ controller: $scope.progApi },
                    //success
                    function (a_data) {
                        $scope.master = a_data;
                        if ($scope.master != null) {
                            $scope.master.notNullField_Scrolled = [];
                            $scope.master.noEditField_Scrolled = [];
                            $scope.master.allReadOnly = false;
                            $scope.master.noDelete = false;
                        }
                        if (a_data.details != null)
                            $scope.details = a_data.details;
                        $scope.totalServerItems = $scope.master.totalCount;
                        $scope.masterData = $scope.master.masterData;
                        angular.copy($scope.masterData, $scope.masterData_old);
                        $scope.master.searchData.prog_No = nvl($window._Prog_No, '');
                        $scope.master.searchData.prog_Id = nvl($window._Prog_Id, '');
                        $scope.searchData = $scope.master.searchData;
                        angular.copy($scope.searchData, $scope.searchData_old);
                        $scope.opData = $scope.master.opData;
                        //多國語系
                        $scope.dicData = $scope.master.dicData;
                        $scope.refreshGridData(0);
                        $scope.loading = false;

                        //不分頁程式
                        if (!$scope.master.isPaging) {
                            $scope.gridMaster.$gridScope.enablePaging = false;
                            $scope.gridMaster.ngGrid.config.useExternalSorting = false;
                            $scope.watch_sortInfo(); //清除watch
                            $scope.watch_pagingOptions(); //清除watch
                        }
                        $scope.$broadcast('inited', null);
                        if ($scope.isQuModal) {
                            $scope.watch_ngGridEventData(); //清除watch
                            $scope.$broadcast('quModalInited', $scope.mScopeData);
                        }

                        //自動高度gridMaster
                        var resizeGridMasterTimer;
                        $scope.resizeGridMaster = function () {
                            var paddingBottom = $scope.resizeOption && $scope.resizeOption.paddingBottomPx ? $scope.resizeOption.paddingBottomPx : $scope._defaultResizeOption.paddingBottomPx;
                            var height = $(window).height() - paddingBottom;
                            $(".gridMasterStyle").css("height", height + "px");
                            if ($scope.gridMaster.$gridServices)
                                $scope.gridMaster.$gridServices.DomUtilityService.RebuildGrid($scope.gridMaster.$gridScope, $scope.gridMaster.ngGrid);
                        }
                        var enable = $scope.resizeOption && $scope.resizeOption.enable ? $scope.resizeOption.enable : $scope._defaultResizeOption.enable;
                        if ($(".gridMasterStyle").length > 0 && enable) {
                            $scope.resizeGridMaster();
                            $(window).resize(function () {
                                clearTimeout(resizeGridMasterTimer);
                                if ($scope.isShowEditPanel == false) {
                                    resizeGridMasterTimer = setTimeout($scope.resizeGridMaster, 100);
                                }
                            });
                        }

                        $scope.doInitReady();
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        var msg = ksijsLocalized.angular.serverInitErrorMsg;/*載入程式初始設定時發生錯誤!*/
                        $scope.error = msg + '\n' + a_err.data;

                        if (typeof a_err.data != 'undefined') {
                            if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                        }
                    }
                );
            },//-- end init
            //--查詢doSearch ----查詢事件 Resource.action([parameters], postData, [success], [error])
            onBtnSearchClick: function ($scope) {
                var l_Form = $('form[name=searchForm]');
                //請輸入必填欄位！
                if (l_Form.hasClass('ng-invalid-required') && l_Form.hasClass('ng-invalid-required')) {
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    swal(msg, '', 'warning').then(function () {
                        var l_requiredObj = $scope.searchForm.$error.required[0].$name;
                        setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    }, function () { });
                    return;
                }
                //執行查詢前事件 searching ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;

                /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                                若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function (data) {
                    if (l_arg.cancel) {
                        if (l_arg.message)
                            swal(l_arg.message, "", "warning").catch(swal.noop);
                        return;
                    }
                    $scope.clearSortInfo();
                    $scope.gridMaster.ngGrid.rowMap = [];
                    if ($scope.master.isPaging) {
                        //一律移到第一頁
                        if ($scope.pagingOptions.currentPage != 1) {
                            $scope.pagingOptions.currentPage = 1; //會觸發$scope.doSearch();
                        }
                        else $scope.doSearch();
                    }
                    else {
                        $scope.doSearch();
                    }
                });

                $scope.$broadcast('searching', l_arg);

                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }
            },
            //--查詢doSearch ----查詢事件 Resource.action([parameters], postData, [success], [error])
            doSearch: function ($scope) {
                $('#searchModal').modal('hide');
                $scope.loading = true;
                $scope.masterData_old = [];
                $scope.searchData.pageSize = $scope.pagingOptions.pageSize;
                ksiServer.search({ controller: $scope.progApi }, $scope.master.searchData,
                    //success
                    function (a_data) {
                        //設定form為未修改
                        if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                        //clear selected
                        if ($scope.gridMaster != null) {
                            $scope.gridMaster.selectAll(false);
                        }
                        $scope.totalServerItems = a_data.totalCount;
                        $scope.masterData = a_data.masterData;
                        angular.copy($scope.masterData, $scope.masterData_old);
                        $scope.refreshGridData(0);
                        $scope.loading = false;
                        $scope.setStatus(ksiEnum.status.browse);
                        $scope.$broadcast('searched', null);

                        if (window._Layout == "_MS") {
                            if ($scope.curRowId == 0 && $scope.totalServerItems > 0) {
                                $scope.doEdit($scope.masterData[0]);
                            }
                        }
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        var msg = ksijsLocalized.angular.doSearchErrorMsg;/*查詢資料時發生錯誤！*/
                        $scope.error = msg + '\n' + a_err.data;

                        var l_arg = new Object();
                        l_arg.error = a_err;
                        l_arg.msg = $scope.error;
                        l_arg.isShowMessage = true;
                        $scope.$broadcast('searched_error', l_arg);

                        if (typeof a_err.data != 'undefined') {
                            if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, "", "error").catch(swal.noop);
                        }
                    }
                );
            },
            doSave: function ($scope) {
                var l_masterForm = $('form[name=masterForm]');
                //請輸入必填欄位！
                if (l_masterForm.hasClass('ng-invalid-required')) {
                    var l_requiredObj = $scope.masterForm.$error.required[0].$name;
                    var title = $("label[for='" + l_requiredObj + "']").text().trim(); //若欄位有label取標題
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    if (title) {
                        swal(msg + '[' + title + ']', "", "warning").catch(swal.noop);
                    } else {
                        swal(msg, "", "warning").catch(swal.noop);
                    }

                    setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    return;
                }
                if (l_masterForm.hasClass('ng-invalid-date')) {
                    var msg = ksijsLocalized.angular.dateFieldErrorMsg;/*紅色欄位日期錯誤，請修正！*/
                    swal(msg, "", "warning").catch(swal.noop);
                    var l_requiredObj = $scope.masterForm.$error.date[0].$name;
                    setTimeout(function () {
                        setFocusByName(l_requiredObj);
                    }, 10);
                    return;
                }
                if (l_masterForm.hasClass('ng-invalid')) {
                    var msg = ksijsLocalized.angular.fieldErrorMsg;/*紅色欄位錯誤，請修正！*/
                    swal(msg, "", "warning").catch(swal.noop);
                    return;
                }
                //--------------------------------------------------------
                //新增儲存 doSave - insert -------------------------------
                //--------------------------------------------------------
                if ($scope.status == ksiEnum.status.insert) {
                    //產生異動資料 delta ---------------
                    var l_delta = newDeltaMD();
                    l_delta.searchData = $scope.searchData;
                    //單檔
                    $scope.masterDelta.oldRow = null;
                    $scope.masterDelta.newRow = $scope.editRow;
                    l_delta.masterRow = $scope.masterDelta;
                    //明細檔
                    if ($scope.details.length > 0) {
                        for (var i = 0; i < $scope.details.length; i++) {
                            var l_deltaDetail = new newDeltaDetail();
                            l_deltaDetail.id = i.toString();
                            for (var j = 0; j < $scope.detailsData[i].length; j++) {
                                var l_deltaRow = newDeltaRow();
                                l_deltaRow.newRow = $scope.detailsData[i][j];
                                l_deltaDetail.rows.push(l_deltaRow);
                            }
                            l_delta.details.push(l_deltaDetail);
                        }
                    }
                    //執行存檔前事件 posting ---------------
                    var l_arg = new Object();
                    l_arg.status = ksiEnum.status.insert;
                    l_arg.oldRow = l_delta.masterRow.oldRow;
                    l_arg.newRow = l_delta.masterRow.newRow;
                    l_arg.message = '';
                    l_arg.cancel = false;
                    if ($scope.details.length > 0)
                        l_arg.details = l_delta.details;

                    /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                    l_arg.defer = $q.defer();
                    l_arg.async = false;
                    l_arg.defer.promise.then(function () {

                        if (l_arg.cancel) {
                            if (l_arg.message)
                                swal(l_arg.message, "", "warning").catch(swal.noop);
                            return;
                        }
                        //開始 insert 到server ---------------
                        $scope.loading = true;
                        //傳輸到server
                        ksiServer.insert({ controller: $scope.progApi }, l_delta,
                            //success
                            function (a_data) {
                                $scope.loading = false;
                                //設定form為未修改
                                if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                                setNewRowId(a_data.curRow, $scope.masterData);
                                $scope.editRow = copyRow(a_data.curRow); //回傳異動後Row置換editRow
                                $scope.masterData.unshift(a_data.curRow);
                                $scope.refreshGridData(0);
                                $scope.doEdit(a_data.curRow);
                                //執行存檔後事件
                                var l_arg = new Object();
                                if (!a_data.message) {
                                    /*存檔成功！*/
                                    l_arg.msg = ksijsLocalized.angular.doSaveSuccessMsg;
                                } else {
                                    /*存檔成功！*/
                                    l_arg.msg = ksijsLocalized.angular.doSaveSuccessMsg + "\\n" + a_data.message;
                                }

                                l_arg.status = ksiEnum.status.insert;
                                l_arg.newRow = a_data.curRow;
                                l_arg.isShowMessage = true;
                                $scope.$broadcast('posted', l_arg);
                                if (l_arg.isShowMessage)
                                    swal(l_arg.msg, '', 'success').catch(swal.noop);
                            },
                            //error
                            function (a_err) {
                                $scope.loading = false;
                                var l_msg = '';
                                /*主鍵值*/
                                if (a_err.data.indexOf(ksijsLocalized.angular.doSavePrimaryKey) == -1) {
                                    l_msg = ksijsLocalized.angular.doSaveInsertErrorMsg + '\n';/*新增資料時發生錯誤！*/
                                }
                                l_msg = l_msg + a_err.data;
                                //$scope.error = '新增資料時發生錯誤! ' + '\n' + a_err.data;
                                $scope.error = l_msg;

                                //執行存檔後發生錯誤事件
                                var l_arg = new Object();
                                l_arg.status = ksiEnum.status.insert;
                                l_arg.error = a_err;
                                l_arg.oldRow = l_delta.masterRow.oldRow;
                                l_arg.newRow = l_delta.masterRow.newRow;
                                l_arg.msg = $scope.error;
                                l_arg.isShowMessage = true;
                                $scope.$broadcast('posted_error', l_arg);

                                if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);

                            });
                    });

                    $scope.$broadcast('posting', l_arg);

                    if (l_arg.async == false) {
                        l_arg.defer.resolve();
                    }

                }
                //--------------------------------------------------------
                //修改儲存 doSave - edit -----------------------------
                //--------------------------------------------------------
                else if ($scope.status == ksiEnum.status.edit) {
                    //產生異動資料 delta ---------------
                    var l_delta = newDeltaMD();
                    l_delta.prog_No = $scope.progNo;
                    l_delta.searchData = $scope.searchData;
                    //主檔
                    $scope.masterDelta.newRow = $scope.editRow;
                    l_delta.masterRow = $scope.masterDelta;
                    //明細檔
                    if ($scope.details.length > 0) {
                        for (var i = 0; i < $scope.details.length; i++) {
                            var l_deltaDetail = new newDeltaDetail();
                            l_deltaDetail.id = i.toString();
                            //產生新增、修改之資料
                            for (var j = 0; j < $scope.detailsData[i].length; j++) {
                                var l_row = $scope.detailsData[i][j];
                                //新增之明細
                                if (isEmpty(l_row['ROWSEQ_O'])) {
                                    var l_deltaRow = newDeltaRow();
                                    l_deltaRow.newRow = $scope.detailsData[i][j];
                                    l_deltaDetail.rows.push(l_deltaRow);
                                }
                                //修改之明細
                                else {
                                    var l_deltaRow = newDeltaRow();
                                    l_deltaRow.newRow = $scope.detailsData[i][j];
                                    l_deltaRow.oldRow = getRowByField('ROWSEQ_O', l_row['ROWSEQ_O'], $scope.detailsData_old[i]);
                                    l_deltaDetail.rows.push(l_deltaRow);
                                }
                            }
                            //產生刪除之資料
                            for (var j = 0; j < $scope.detailsData_old[i].length; j++) {
                                var l_row = $scope.detailsData_old[i][j];
                                if (getRowByField('ROWSEQ_O', l_row['ROWSEQ_O'], $scope.detailsData[i]) == null) {
                                    var l_deltaRow = newDeltaRow();
                                    l_deltaRow.newRow = null;
                                    l_deltaRow.oldRow = $scope.detailsData_old[i][j];
                                    l_deltaDetail.rows.push(l_deltaRow);
                                }
                            }
                            l_delta.details.push(l_deltaDetail);
                        }
                    }
                    //執行存檔前事件 posting ---------------
                    var l_arg = new Object();
                    l_arg.status = ksiEnum.status.edit;
                    l_arg.oldRow = l_delta.masterRow.oldRow;
                    l_arg.newRow = l_delta.masterRow.newRow;
                    l_arg.message = '';
                    l_arg.cancel = false;
                    if ($scope.details.length > 0)
                        l_arg.details = l_delta.details;

                    /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                    l_arg.defer = $q.defer();
                    l_arg.async = false;
                    l_arg.defer.promise.then(function (data) {

                        if (l_arg.cancel) {
                            if (l_arg.message)
                                swal(l_arg.message, '', 'warning').catch(swal.noop);
                            return;
                        }
                        //開始 edit 到server ---------------
                        $scope.loading = true;
                        //傳輸到server
                        ksiServer.edit({ controller: $scope.progApi }, l_delta,
                            //success
                            function (a_data) {
                                $scope.loading = false;
                                if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                                $scope.editRow = copyRow(a_data.curRow); //回傳異動後Row置換editRow
                                var l_pos = indexOfRow($scope.masterDelta.oldRow, $scope.masterData);
                                $scope.masterData[l_pos] = a_data.curRow; //取代oldRow那一筆
                                $scope.masterDelta.oldRow = copyRow(a_data.curRow);//取代oldRow那一筆
                                $scope.refreshGridData(a_data.curRow["ROWSEQ"]);
                                //多檔，明細的處理
                                if ($scope.details.length > 0) {
                                    $scope.doRefreshDetail(a_data.curRow);
                                }
                                //執行存檔後事件
                                var l_arg = new Object();
                                if (!a_data.message) {
                                    /*存檔成功！*/
                                    l_arg.msg = ksijsLocalized.angular.doSaveSuccessMsg;
                                } else {
                                    /*存檔成功！*/
                                    l_arg.msg = ksijsLocalized.angular.doSaveSuccessMsg + "\\n" + a_data.message;
                                }
                                l_arg.status = ksiEnum.status.edit;
                                l_arg.isShowMessage = true;
                                $scope.$broadcast('posted', l_arg);
                                if (l_arg.isShowMessage) swal(l_arg.msg, '', 'success').catch(swal.noop);
                                //$window.alert("存檔成功！");
                                //執行捲動事件 scrolled ----------------
                                $scope.onScrolled($scope.editRow);
                            },
                            //error
                            function (a_err) {
                                $scope.loading = false;
                                //$scope.error = '修改資料時發生錯誤! ' + '\n' + a_err.data;
                                /*修改資料時發生錯誤！*/
                                $scope.error = ksijsLocalized.angular.doSaveEditErrorMsg + '\n' + a_err.data;

                                //執行存檔後發生錯誤事件
                                var l_arg = new Object();
                                l_arg.status = ksiEnum.status.edit;
                                l_arg.error = a_err;
                                l_arg.oldRow = l_delta.masterRow.oldRow;
                                l_arg.newRow = l_delta.masterRow.newRow;
                                l_arg.msg = $scope.error;
                                l_arg.isShowMessage = true;
                                $scope.$broadcast('posted_error', l_arg);

                                if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);
                            });

                    });

                    $scope.$broadcast('posting', l_arg);

                    if (l_arg.async == false) {
                        l_arg.defer.resolve();
                    }

                }
            },
            //--主檔批次儲存
            doBatchSave: function ($scope) {
                //--------------------------------------------------------
                //批次儲存 doBatchSave - insert or edit or delete --------
                //--------------------------------------------------------
                var l_masterForm = $('form[name=masterForm]');
                //請輸入必填欄位！
                if (l_masterForm.hasClass('ng-invalid-required')) {
                    var l_requiredObj = $scope.masterForm.$error.required[0].$name;
                    var title = $("label[for='" + l_requiredObj + "']").text().trim(); //若欄位有label取標題
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    if (title) {
                        swal(msg + '[' + title + ']', "", "warning").catch(swal.noop);
                    } else {
                        swal(msg, "", "warning").catch(swal.noop);
                    }

                    setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    return;
                }
                if (l_masterForm.hasClass('ng-invalid-date')) {
                    var msg = ksijsLocalized.angular.dateFieldErrorMsg;/*紅色欄位日期錯誤，請修正！*/
                    swal(msg, "", "warning").catch(swal.noop);
                    var l_requiredObj = $scope.masterForm.$error.date[0].$name;
                    setTimeout(function () {
                        setFocusByName(l_requiredObj);
                    }, 10);
                    return;
                }
                if (l_masterForm.hasClass('ng-invalid')) {
                    var msg = ksijsLocalized.angular.fieldErrorMsg;/*紅色欄位錯誤，請修正！*/
                    swal(msg, "", "warning").catch(swal.noop);
                    return;
                }

                if ($scope.status == ksiEnum.status.browse) {
                    //產生主檔異動資料 delta ---------------
                    var l_delta = newDeltaMD();
                    l_delta.searchData = $scope.searchData;
                    //產生新增、修改之資料
                    for (var j = 0; j < $scope.masterData.length; j++) {
                        var l_row = $scope.masterData[j];
                        //新增之明細
                        if (isEmpty(l_row['ROWSEQ_O'])) {
                            var l_deltaRow = newDeltaRow();
                            l_deltaRow.newRow = $scope.masterData[j];
                            l_deltaRow.oldRow = null;
                            l_delta.masterRows.push(l_deltaRow);
                        }
                        //修改之明細
                        else {
                            var l_deltaRow = newDeltaRow();
                            l_deltaRow.newRow = $scope.masterData[j];
                            l_deltaRow.oldRow = getRowByField('ROWSEQ_O', l_row['ROWSEQ_O'], $scope.masterData_old);
                            l_delta.masterRows.push(l_deltaRow);
                        }
                    }
                    //產生刪除之資料
                    for (var j = 0; j < $scope.masterData_old.length; j++) {
                        var l_row = $scope.masterData_old[j];
                        if (getRowByField('ROWSEQ_O', l_row['ROWSEQ_O'], $scope.masterData) == null) {
                            var l_deltaRow = newDeltaRow();
                            l_deltaRow.newRow = null;
                            l_deltaRow.oldRow = $scope.masterData_old[j];
                            l_delta.masterRows.push(l_deltaRow);
                        }
                    }

                    //執行存檔前事件 posting ---------------
                    var l_arg = new Object();
                    l_arg.status = ksiEnum.status.edit;
                    l_arg.oldRow = null;
                    l_delta.masterRow.newRow = new Object();
                    l_arg.newRow = l_delta.masterRow.newRow;
                    l_arg.rows = l_delta.masterRows;
                    l_arg.message = '';
                    l_arg.cancel = false;


                    /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                    l_arg.defer = $q.defer();
                    l_arg.async = false;
                    l_arg.defer.promise.then(function (data) {
                        if (l_arg.cancel) {
                            if (l_arg.message)
                                swal(l_arg.message, '', 'warning').catch(swal.noop);
                            return;
                        }
                        //開始 Batch Save 到server ---------------
                        $scope.loading = true;
                        ksiServer.batchSave({ controller: $scope.progApi }, l_delta,
                            //success
                            function (a_data) {
                                $scope.loading = false;
                                angular.copy($scope.masterData, $scope.masterData_old);
                                $scope.setStatus(ksiEnum.status.browse);
                                //設定form為未修改
                                if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                                //執行存檔後事件
                                var l_arg = new Object();
                                l_arg.isShowMessage = true;
                                l_arg.isReSearch = true;
                                $scope.$broadcast('posted', l_arg);
                                if (l_arg.isShowMessage) {
                                    /*存檔成功！*/
                                    swal(ksijsLocalized.angular.doSaveSuccessMsg, '', 'success').then(function () {
                                        //自動查詢
                                        if (l_arg.isReSearch)
                                            $scope.onBtnSearchClick();
                                    }, function () { });
                                }
                            },
                            //error
                            function (a_err) {
                                $scope.loading = false;
                                /*〔批次儲存〕資料時發生錯誤！*/
                                $scope.error = ksijsLocalized.angular.doBatchSaveErrorMsg + '\n' + a_err.data;

                                //執行存檔後發生錯誤事件
                                var l_arg = new Object();
                                l_arg.status = ksiEnum.status.insert;
                                l_arg.error = a_err;
                                l_arg.oldRow = l_delta.masterRow.oldRow;
                                l_arg.newRow = l_delta.masterRow.newRow;
                                l_arg.msg = $scope.error;
                                l_arg.isShowMessage = true;
                                $scope.$broadcast('posted_error', l_arg);

                                if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);

                            });
                    });

                    $scope.$broadcast('posting', l_arg);

                    if (l_arg.async == false) {
                        l_arg.defer.resolve();
                    }

                }
            },
            //--刪除doDelete ----刪除事件 Resource.action([parameters], postData, [success], [error])
            doDelete: function ($scope) {
                if ($scope.gridMasterData.length < 1) {
                    /*無資料可供刪除！*/
                    swal(ksijsLocalized.angular.doDeleteNoDataMsg, '', 'info').catch(swal.noop);
                    return;
                }
                //產生異動資料 delta ---------------
                var l_delta = newDeltaMD();
                l_delta.searchData = $scope.searchData;
                //主檔
                $scope.masterDelta.oldRow = $scope.curRow[0];
                $scope.masterDelta.newRow = null;
                l_delta.masterRow = $scope.masterDelta;
                //明細檔
                if ($scope.details.length > 0) {
                    //在GridMaster界面刪除資料(無Detail資料)
                    if (!$scope.isShowEditPanel) {
                        l_delta.type = "DEL_D_ALL";
                    }
                    //在Edit Panel界面刪除資料(無Detail資料)
                    else {
                        for (var i = 0; i < $scope.details.length; i++) {
                            var l_deltaDetail = new newDeltaDetail();
                            l_deltaDetail.id = i.toString();
                            for (var j = 0; j < $scope.detailsData_old[i].length; j++) {
                                var l_deltaRow = newDeltaRow();
                                l_deltaRow.oldRow = $scope.detailsData_old[i][j];
                                l_deltaDetail.rows.push(l_deltaRow);
                            }
                            l_delta.details.push(l_deltaDetail);
                        }
                    }
                }
                //執行刪除前事件 deleting
                var l_arg = new Object();
                l_arg.oldRow = l_delta.masterRow.oldRow;
                l_arg.newRow = l_delta.masterRow.newRow;
                l_arg.alertMessage = ksijsLocalized.angular.doRemoveRowMsg;
                l_arg.message = '';
                l_arg.cancel = false;
                if ($scope.details.length > 0)
                    l_arg.details = l_delta.details;

                /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                                若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function (data) {
                    if (l_arg.cancel) {
                        if (l_arg.message)
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }

                    swal({
                        /*確定刪除多筆資料！*/
                        title: l_arg.alertMessage,
                        text: "",
                        type: 'warning',
                        showCancelButton: true
                    }).then(function () {
                        //找到上一筆資料的RowId
                        $scope.nearRowId = getNearRowIdWithMap($scope.curRow[0], $scope.gridMasterData, $scope.gridMaster.ngGrid.rowMap);
                        $scope.curRowId = $scope.curRow[0]["ROWSEQ"];
                        //若是第1筆
                        if ($scope.nearRowId == $scope.curRowId) $scope.nearRowId = 0;
                        //開始 刪除 到server ---------------
                        $scope.loading = true;
                        //傳輸到server
                        ksiServer.delete({ controller: $scope.progApi }, l_delta,
                            //success
                            function (a_data) {
                                $scope.loading = false;

                                var l_arg = new Object();
                                l_arg.msg = ksijsLocalized.angular.doDeletedMsg;/*資料已刪除！*/
                                l_arg.status = ksiEnum.status.delete;
                                l_arg.oldRow = a_data.curRow;
                                l_arg.isShowMessage = true;
                                $scope.$broadcast('deleted', l_arg);

                                if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                                var l_pos = indexOfRow($scope.masterDelta.oldRow, $scope.gridMasterData);
                                //目前在編輯
                                if ($scope.isShowEditPanel) {
                                    //找到刪除資料在Grid內的上一筆row
                                    var l_nearRow = getNearRowWithMap($scope.masterDelta.oldRow, $scope.gridMasterData, $scope.gridMaster.ngGrid.rowMap);
                                    if (l_nearRow == null) {
                                        $scope.doInsert();
                                    }
                                    else $scope.doEdit(l_nearRow);
                                }
                                $scope.masterData.splice(l_pos, 1); //實際刪除
                                $scope.refreshGridData($scope.nearRowId);//focus到刪除資料的上一筆

                                if (l_arg.isShowMessage)
                                    swal(l_arg.msg, '', 'success').catch(swal.noop);
                            },
                            //error
                            function (a_err) {
                                $scope.loading = false;
                                /*刪除資料時發生錯誤！*/
                                $scope.error = ksijsLocalized.angular.doDeleteErrorMsg + '\n' + a_err.data;

                                if (typeof a_err.data != 'undefined') {
                                    if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                                }
                            });

                        if (!$scope.$$phase) {
                            $scope.$apply();
                        }
                    }, function () { })


                });

                $scope.$broadcast('deleting', l_arg);

                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }

            },
            //--清空明細資料doClearDetail
            doClearDetail: function ($scope) {
                $scope.detailsData = [];
                $scope.detailsData_old = [];
                $scope.curRowId_D = [];
                for (var i = 0; i < $scope.details.length; i++) {
                    $scope.detailsData.push([]);
                    $scope.curRowId_D.push(0);
                }
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].ngGrid) {
                        $scope.gridDetails[i].selectAll(false);
                        //datepickerIni();
                        var l_gridId = $scope.gridDetails[i].ngGrid.gridId;
                        unCheckGridAllSelected(l_gridId);
                    }
                }
            },
            //--清空明細資料 doClearMaster
            doClearMaster: function ($scope) {
                $scope.masterData = [];
                $scope.masterData_old = [];
                $scope.refreshGridData(0);
                $scope.gridMaster.selectAll(false);
                var l_gridId = $scope.gridMaster.ngGrid.gridId;
                unCheckGridAllSelected(l_gridId);
            },
            //--刷新MasterGird畫面--
            doRebuildMasterGrid: function ($scope) {
                $timeout(
                    //gridMaster RebuildGrid
                    function () {
                        if ($scope.gridMaster.$gridServices)
                            $scope.gridMaster.$gridServices.DomUtilityService.RebuildGrid($scope.gridMaster.$gridScope, $scope.gridMaster.ngGrid);

                        //Scroll to selected item
                        $scope.scroll2Row($scope.gridMaster);
                    }, 100);
            },
            //--刷新所有DetailGrid畫面--
            doRebuildDetailGrids: function ($scope) {
                $timeout(
                    //gridDetails RebuildGrid
                    function () {
                        for (var i = 0; i < $scope.gridDetails.length; i++) {
                            if ($scope.gridDetails[i].ngGrid) {
                                if ($scope.gridDetails[i].$gridServices)
                                    $scope.gridDetails[i].$gridServices.DomUtilityService.RebuildGrid($scope.gridDetails[i].$gridScope, $scope.gridDetails[i].ngGrid);
                                //datepickerIni();
                                var l_gridId = $scope.gridDetails[i].ngGrid.gridId;
                                unCheckGridAllSelected(l_gridId);
                            }
                        }
                    }, 100);
            },
            //--刷新明細資料doRefreshDetail ---- Resource.action([parameters], postData, [success], [error])
            doRefreshDetail: function ($scope, a_oldRow) {

                //clearSortInfo, clear rowMap
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].ngGrid) {
                        this.clearSortInfo_D($scope, $scope.gridDetails[i]);
                        $scope.gridDetails[i].ngGrid.rowMap = [];
                    }
                }
                //若是新增，則清空Detail
                if (a_oldRow == null) {
                    this.doClearDetail($scope);
                    $scope.$broadcast('doRefreshDetailed', null);
                    return;
                }
                //若是編輯 -------------------------------
                if ($scope.gridMasterData.length < 1) {
                    $scope.$broadcast('doRefreshDetailed', null);
                    return;
                }
                //產生異動資料Delta
                //產生異動資料 delta ---------------
                var l_delta = newDeltaMD();
                l_delta.searchData = $scope.searchData;
                //單檔
                $scope.masterDelta.oldRow = a_oldRow;
                $scope.masterDelta.newRow = null;
                l_delta.masterRow = $scope.masterDelta;
                //開始從Server取得Details資料
                $scope.loading = true;
                ksiServer.detail({ controller: $scope.progApi }, l_delta,
                    //success
                    function (a_data) {
                        $scope.loading = false;
                        //放入DetailsData Array
                        $scope.detailsData = [];
                        $scope.detailsData_old = [];
                        $scope.curRowId_D = [];
                        for (var i = 0; i < $scope.details.length; i++) {
                            $scope.detailsData.push(a_data[i.toString()]);
                            $scope.curRowId_D.push(0);
                        }
                        angular.copy($scope.detailsData, $scope.detailsData_old);
                        //Grid資料載入後事件
                        $scope.$broadcast('doRefreshDetailed', l_delta.masterRow);
                        var l_arg = new Object();
                        l_arg.status = $scope.status;
                        for (var i = 0; i < $scope.details.length; i++) {
                            l_arg.index = i;
                            $scope.$broadcast('doSumDetail', l_arg);
                        }
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        /*載入明細資料時發生錯誤！*/
                        $scope.error = ksijsLocalized.angular.doRefreshDetailErrorMsg + '\n' + a_err.data;
                        if (typeof a_err.data != 'undefined') {
                            if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                        }
                    }
                );
            },
            //--刷新下拉資料doRefreshDetail ---- Resource.action([parameters], postData, [success], [error])
            //傳入字串陣列，例: $scope.doRefreshOpData(["COMSYS_ID", "BUYER"]);
            doRefreshOpData: function ($scope, a_opNames, a_target) {
                if (isEmpty(a_opNames)) {
                    return;
                }
                $scope.loading = true;
                //開始從Server刷新下拉資料
                ksiServer.refreshOpData({ controller: $scope.progApi }, a_opNames,
                    //success
                    function (a_data) {
                        $scope.loading = false;
                        var l_newOpData = a_data;
                        //刷新下拉資料
                        for (var l_key in $scope.opData) {
                            for (var l_key2 in l_newOpData) {
                                if (l_key.toUpperCase() == l_key2.toUpperCase())
                                    $scope.opData[l_key] = l_newOpData[l_key2];
                            }
                        }
                        $scope.$broadcast('doRefreshOpDataed', l_newOpData);
                        //$scope.opData = a_data.opData;
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        /*刷新下拉資料時發生錯誤！*/
                        $scope.error = ksijsLocalized.angular.doRefreshOpDataErrorMsg  + '\n' + a_err.data;
                        if (typeof a_err.data != 'undefined') {
                            if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                        }
                    }
                );
            },
            //--QuOther ---- Resource.action([parameters], postData, [success], [error])
            doQuOther: function ($q, $scope, a_deltaQuOther, isLoading) {
                if (isEmpty(a_deltaQuOther)) {
                    return;
                }
                if (isLoading) $scope.loading = true;
                var l_defer = $q.defer();
                //開始從Server QuOther資料
                ksiServer.quOther({ controller: $scope.progApi }, a_deltaQuOther,
                    //success
                    function (a_data) {
                        if (isLoading) $scope.loading = false;
                        //資料
                        l_defer.resolve(a_data);
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        /*查詢資料時發生錯誤！*/
                        $scope.error = ksijsLocalized.angular.doSearchErrorMsg  + '\n' + a_err.data;
                        if (typeof a_err.data != 'undefined') {
                            if ($scope.isShowErrorMessage && a_deltaQuOther.isShowMessage != false) swal($scope.error, '', 'error').catch(swal.noop);
                        }
                        l_defer.reject($scope.error);
                    }
                );
                return l_defer.promise;
            },
            doQuOtherByUrl: function ($q, $scope, a_url, a_deltaQuOther) {
                if (isEmpty(a_deltaQuOther)) {
                    return;
                }
                $scope.loading = true;
                var l_defer = $q.defer();
                //開始從Server QuOther資料
                ksiServer.quOther({ controller: a_url }, a_deltaQuOther,
                    //success
                    function (a_data) {
                        $scope.loading = false;
                        //資料
                        l_defer.resolve(a_data);
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        /*查詢資料時發生錯誤！*/
                        $scope.error = ksijsLocalized.angular.doSearchErrorMsg + '\n' + a_err.data;
                        swal($scope.error, '', 'error').catch(swal.noop);
                        l_defer.reject($scope.error);
                    }
                );
                return l_defer.promise;
            },
            //--QuUpdate ---- Resource.action([parameters], postData, [success], [error])
            doQuUpdate: function ($q, $scope, a_deltaQuOther) {
                if (isEmpty(a_deltaQuOther)) {
                    return;
                }
                $scope.loading = true;
                var l_defer = $q.defer();
                //開始從Server QuUpdate資料
                ksiServer.quUpdate({ controller: $scope.progApi }, a_deltaQuOther,
                    //success
                    function (a_data) {
                        $scope.loading = false;
                        //資料
                        l_defer.resolve(a_data);
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        /*更新資料時發生錯誤！*/
                        $scope.error = ksijsLocalized.angular.doQuUpdateErrorMsg + '\n' + a_err.data;
                        if (typeof a_err.data != 'undefined') {
                            if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                        }
                        l_defer.reject($scope.error);
                    }
                );
                return l_defer.promise;
            },
            //匯出檔案
            doExportFile: function ($scope) {
                var l_Form = $('form[name=searchForm]');
                //請輸入必填欄位！
                if (l_Form.hasClass('ng-invalid-required') && l_Form.hasClass('ng-invalid-required')) {
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    swal(msg, '', 'warning').then(function () {
                        var l_requiredObj = $scope.searchForm.$error.required[0].$name;
                        setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    }, function () { });
                    return;
                }
                if (isEmpty($scope.master.searchData)) {
                    return;
                }
                //執行[匯出檔案]前事件 exportingFile ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;

                /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function () {
                    if (l_arg.cancel) {
                        if (l_arg.message)
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }
                    $scope.loading = true;

                    //開始從Server刷新下拉資料
                    ksiServer.exportFile({ controller: $scope.progApi }, $scope.master.searchData,
                        //success
                        function (a_data) {
                            $scope.loading = false;
                            //執行[匯出檔案]後事件 exportedFile ---------------
                            var l_arg = new Object();
                            l_arg.fileName = a_data.FileName;
                            l_arg.saveName = a_data.SaveName;
                            $scope.$broadcast('exportedFile', l_arg);
                            location.href = '/api/apiSys/getFile?FileName=' + l_arg.fileName + "&SaveName=" + l_arg.saveName;
                        },
                        //error
                        function (a_err) {
                            $scope.loading = false;
                            /*匯出檔案時發生錯誤！*/
                            $scope.error = ksijsLocalized.angular.doExpXLSErrorMsg + '\n' + a_err.data;

                            //執行匯出檔案時發生錯誤事件
                            var l_arg = new Object();
                            l_arg.error = a_err;
                            l_arg.msg = $scope.error;
                            l_arg.isShowMessage = true;
                            $scope.$broadcast('exportingFile_error', l_arg);

                            if (typeof a_err.data != 'undefined') {
                                if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);
                            }
                        }
                    );
                });

                $scope.$broadcast('exportingFile', l_arg);

                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }
            },
            //匯出Excel檔案
            doExpXLS: function ($scope, printType) {
                var l_Form = $('form[name=searchForm]');
                //請輸入必填欄位！
                if (l_Form.hasClass('ng-invalid-required') && l_Form.hasClass('ng-invalid-required')) {
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    swal(msg, '', 'warning').then(function () {
                        var l_requiredObj = $scope.searchForm.$error.required[0].$name;
                        setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    }, function () { });
                    return;
                }
                if (isEmpty($scope.master.searchData)) {
                    return;
                }
                if (l_Form.hasClass('ng-invalid-date')) {
                    var msg = ksijsLocalized.angular.dateFieldErrorMsg;/*紅色欄位日期錯誤，請修正！*/
                    swal(msg, "", "warning").catch(swal.noop);
                    var l_requiredObj = $scope.searchForm.$error.date[0].$name;
                    setTimeout(function () {
                        setFocusByName(l_requiredObj);
                    }, 10);
                    return;
                }
                if (l_Form.hasClass('ng-invalid')) {
                    var msg = ksijsLocalized.angular.fieldErrorMsg;/*紅色欄位錯誤，請修正！*/
                    swal(msg, "", "warning").catch(swal.noop);
                    return;
                }
                //執行[匯出Excel檔案]前事件 expXLSing ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;
                l_arg.printType = printType;

                /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function () {
                    if (l_arg.cancel) {
                        if (l_arg.message)
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }
                    $scope.loading = true;
                    
                    $scope.master.searchData.reportKind = l_arg.printType;
                    
                    //開始從Server刷新下拉資料
                    ksiServer.expXLS({ controller: $scope.progApi }, $scope.master.searchData,
                        //success
                        function (a_data) {
                            $scope.loading = false;
                            //執行[匯出Excel檔案]後事件 expXLSed ---------------
                            var l_arg = new Object();
                            l_arg.fileName = a_data.FileName;
                            l_arg.saveName = a_data.SaveName;
                            l_arg.printType = printType;
                            $scope.$broadcast('expXLSed', l_arg);
                            location.href = '/api/apiSys/getFile?FileName=' + l_arg.fileName + "&SaveName=" + l_arg.saveName;
                        },
                        //error
                        function (a_err) {
                            $scope.loading = false;
                            /*匯出Excel檔案時發生錯誤！*/
                            $scope.error = ksijsLocalized.angular.doExpXLSErrorMsg + '\n' + a_err.data;

                            //執行匯出Excel檔案時發生錯誤事件
                            var l_arg = new Object();
                            l_arg.error = a_err;
                            l_arg.msg = $scope.error;
                            l_arg.isShowMessage = true;
                            $scope.$broadcast('expXLSing_error', l_arg);

                            if (typeof a_err.data != 'undefined') {
                                if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);
                            }
                        }
                    );
                });

                $scope.$broadcast('expXLSing', l_arg);

                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }
            },
            //匯出明細Excel檔案
            doExpDetailXLS: function ($scope) {
                //產生資料 delta ---------------
                var l_delta = newDeltaMD();
                l_delta.searchData = $scope.searchData;
                l_delta.i18n = $scope.master.searchData.i18n;
                //主檔
                $scope.masterDelta.oldRow = $scope.curRow[0];
                $scope.masterDelta.newRow = null;
                l_delta.masterRow = $scope.masterDelta;
                //執行[匯出明細Excel檔案]前事件 expXLSing ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;
                l_arg.oldRow = $scope.masterDelta.oldRow;

                /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                                若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function (data) {
                    if (l_arg.cancel) {
                        if (l_arg.message)
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }
                    $scope.loading = true;

                    //開始從Server刷新下拉資料
                    ksiServer.expDetailXLS({ controller: $scope.progApi }, l_delta,
                        //success
                        function (a_data) {
                            $scope.loading = false;
                            //執行[匯出明細Excel檔案]後事件 expXLS_Ded ---------------
                            var l_arg = new Object();
                            l_arg.fileName = a_data.FileName;
                            l_arg.saveName = a_data.SaveName;
                            $scope.$broadcast('expDetailXLSed', l_arg);
                            location.href = '/api/apiSys/getFile?FileName=' + l_arg.fileName + "&SaveName=" + l_arg.saveName;
                        },
                        //error
                        function (a_err) {
                            $scope.loading = false;
                            /*匯出明細Excel檔案時發生錯誤！*/
                            $scope.error = ksijsLocalized.angular.doExpDetailXLSErrorMsg + '\n' + a_err.data;

                            //執行匯出明細Excel檔案時發生錯誤事件
                            var l_arg = new Object();
                            l_arg.error = a_err;
                            l_arg.msg = $scope.error;
                            l_arg.isShowMessage = true;
                            $scope.$broadcast('expDetailXLSing_error', l_arg);

                            if (typeof a_err.data != 'undefined') {
                                if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);
                            }
                        });
                });

                $scope.$broadcast('expDetailXLSing', l_arg);

                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }

            },
            //新版執行列印、匯出Pdf檔案 2016.03.16 by Bin
            doPrint: function ($scope, printType, $event) {
                var l_Form = $('form[name=searchForm]');
                //請輸入必填欄位！
                if (l_Form.hasClass('ng-invalid-required') && l_Form.hasClass('ng-invalid-required')) {
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    swal(msg, '', 'warning').then(function () {
                        var l_requiredObj = $scope.searchForm.$error.required[0].$name;
                        setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    }, function () { });
                    return;
                }
                if (isEmpty($scope.master.searchData)) {
                    return;
                }

                $scope.ifDirtyAndGo($event, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                    
                    //執行列印前事件 printing ---------------
                    var l_arg = new Object();
                    l_arg.message = '';
                    l_arg.printType = printType;
                    l_arg.cancel = false;
                    l_arg.isConfirm = false;

                    /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                    l_arg.defer = $q.defer();
                    l_arg.async = false;
                    l_arg.defer.promise.then(function (data) {
                        if (l_arg.cancel) {
                            if (l_arg.message)
                                swal(l_arg.message, '', 'warning').catch(swal.noop);
                            return;
                        }
                        $scope.isConfirmPrintOK = l_arg.isConfirm;
                        $scope.loading = true;
                        $scope.master.searchData.reportKind = ksiEnum.printType[l_arg.printType];
                        //開始從Server刷新下拉資料
                        ksiServer.print({ controller: $scope.progApi }, $scope.master.searchData,
                            //success
                            function (a_data) {
                                $scope.loading = false;
                                //執行列印後事件 printed ---------------
                                var l_arg2 = new Object();
                                l_arg2.isOK = true;
                                l_arg2.data = a_data;
                                if ($scope.isConfirmPrintOK) {
                                    $('#print-alert').removeClass('hide');
                                }
                                $scope.$broadcast('printed', l_arg2);

                                var l_RptKind = l_arg.printType;
                                //預覽
                                if (l_RptKind == "PREVIEW") {
                                    var myWindow = window.open('/System/ReportViewer?RptTitle=' + a_data.RptTitle + '&RptFileName=' + a_data.RptFileName, '', 'top=20,left=150,width=800,height=600,scrollbars=no,resizable=yes,menubar=no,status=no, location=no, addressbar=no');
                                    myWindow.focus();
                                }
                                else
                                    location.href = '/System/GetReport?RptTitle=' + a_data.RptTitle + '&RptFileName=' + a_data.RptFileName;

                            },
                            //error
                            function (a_err) {
                                $scope.loading = false;
                                /*執行列印時發生錯誤！*/
                                //$scope.error = ksijsLocalized.angular.doPrintErrorMsg  + '\n' + a_err.data;
                                $scope.error = ksijsLocalized.angular.doPrintErrorMsg + '\n' + a_err.data;

                                //執行列印時發生錯誤事件
                                var l_arg = new Object();
                                l_arg.error = a_err;
                                l_arg.msg = $scope.error;
                                l_arg.isShowMessage = true;
                                $scope.$broadcast('printing_error', l_arg);

                                if (typeof a_err.data != 'undefined') {
                                    if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);
                                }
                            });
                    });

                    $scope.$broadcast('printing', l_arg);

                    if (l_arg.async == false) {
                        l_arg.defer.resolve();
                    }

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }

                }, { title: ksijsLocalized.angular.doPrintConfirmMsg });/*﹝資料已修改﹞尚未儲存！列印時將以已儲存資料為主，仍要繼續嗎？*/
            },
            //執行列印成功事件
            doPrinted: function ($scope, a_isOK) {
                if (isEmpty($scope.master.searchData)) {
                    return;
                }
                //執行列印後事件 printed ---------------
                var l_arg2 = new Object();
                l_arg2.isOK = a_isOK;

                /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                                若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg2.defer = $q.defer();
                l_arg2.async = false;
                l_arg2.defer.then(function (data) {
                    if (!l_arg2.isOK) return;
                    //成功則執行
                    $scope.loading = true;
                    //開始call server
                    ksiServer.printed({ controller: $scope.progApi }, $scope.master.searchData,
                        //success
                        function (a_data) {
                            $scope.loading = false;
                        },
                        //error
                        function (a_err) {
                            $scope.loading = false;
                            /*執行列印成功事件發生錯誤！*/
                            $scope.error = ksijsLocalized.angular.doPrintedMsg  + '\n' + a_err.data;
                            if (typeof a_err.data != 'undefined') {
                                if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                            }
                        });
                });

                $scope.$broadcast('printed', l_arg2);

                if (l_arg2.async == false) {
                    l_arg2.defer.resolve();
                }

            },
            //判斷按鍵是否為顯示或唯讀
            isBtnShow: function ($scope, a_btnName) {
                var l_btnSet = [];
                if ($scope.status == ksiEnum.status.insert) {
                    l_btnSet = ['editpanel', 'save', 'savetemp', 'search'];
                    l_btnSet.push('goback', 'first', 'prior', 'next', 'last');
                }
                else if ($scope.status == ksiEnum.status.edit) {
                    l_btnSet = ['insert', 'editpanel', 'copy', 'save', 'savetemp', 'delete', 'search', 'byself'];
                    l_btnSet.push('goback', 'first', 'prior', 'next', 'last');
                }
                else if ($scope.status == ksiEnum.status.search) {
                    l_btnSet = ['searchpanel'];
                }
                else if ($scope.status == ksiEnum.status.browse) {
                    l_btnSet = ['insert', 'delete', 'search', 'print'];
                }
                if (isInArray(a_btnName, l_btnSet))
                    return true;
                else return false;
            },
            //判斷是否為唯讀
            isReadOnly: function ($scope, a_srcField) {
                if ($scope.master == null) return true;
                var l_ReadOnlyFields = "";
                //新增狀態
                if ($scope.status == ksiEnum.status.insert) {
                    //不可修改
                    l_ReadOnlyFields = $scope.master.noEditField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                } else if ($scope.status == ksiEnum.status.browse) {
                    return true;
                }
                //其他狀態
                else {
                    //不可修改，但可新增
                    l_ReadOnlyFields = $scope.master.noEditButInsertField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                    //不可修改
                    l_ReadOnlyFields = $scope.master.noEditField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                }
                //全部唯讀
                if ($scope.master.allReadOnly) {
                    return true;
                } else {
                    //不可修改
                    l_ReadOnlyFields = $scope.master.noEditField_Scrolled;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                    return false;
                }
            },
            onScrolled: function ($scope, a_oldRow) {
                var l_arg = new Object();
                l_arg.oldRow = a_oldRow;
                l_arg.newRow = null;
                l_arg.notNullField = [];
                l_arg.noEditField = [];
                l_arg.allReadOnly = false;
                l_arg.noDelete = false;
                $scope.$broadcast('scrolled', l_arg);
                $scope.master.notNullField_Scrolled = l_arg.notNullField;
                $scope.master.noEditField_Scrolled = l_arg.noEditField;
                $scope.master.allReadOnly = l_arg.allReadOnly;//全部唯讀
                $scope.master.noDelete = l_arg.noDelete;//不可刪除
            },
            isCellError: function (obj_na, type) {
                if (type) {
                    if ($('#' + obj_na).hasClass("ng-invalid" + "-" + type)) {
                        return true;
                    }
                    else {
                        return false;
                    }
                } else {
                    if ($('#' + obj_na).hasClass("ng-invalid")) {
                        return true;
                    }
                    else {
                        return false;
                    }
                }
            },
            isCellError_Date: function (obj_na) {
                if ($('#' + obj_na).hasClass("ng-invalid-date")) {
                    return true;
                }
                else {
                    return false;
                }
            },
            ////廢棄
            //--顯示QuModal查詢子視窗
            //showQuModal:  function ($scope, $sce, a_arg)
            //{
            //    var i = 0;
            //    var l_obj = window.parent;
            //    if (l_obj != window.top)
            //    {
            //        i++;
            //        l_obj = l_obj.parent;
            //    }
            //    //$scope.quModalUrl = '';
            //    $scope.quModalData = a_arg;
            //    //$scope.quModalUrl = $sce.trustAsResourceUrl(a_arg.url);              
            //    showQuModal();
            //},
            //--QuModal查詢子視窗顯示事件 doQuModal ----------------------------------------
            doQuModal: function ($scope, a_sender, a_gridRow) {
                //取得關連Cell
                //if (a_gridRow != null)
                //{
                //    var a_gridId = a_gridRow.$parent.$parent.gridId;
                //    var l_id = a_gridId + '_' + a_gridRow.col.field + '_' + a_gridRow.$parent.$index;
                //}

                //開放給子視窗存取
                window.scope = $scope;
                var l_row = null;
                var l_arg = new Object();
                //初始化傳遞參數
                angular.forEach($scope.quModals, function (a_row) {
                    a_row['isShow'] = false;
                    a_row['sender'] = a_row['sender'].toUpperCase();
                    //將與sender名稱一樣的modal顯示出來
                    if (a_row['sender'] == a_sender.toUpperCase()) {
                        //將參數copy到arg
                        l_arg = copyRowWithExec(a_row, 'quScope;srcUrl;url;isShow');
                        l_row = a_row;
                        a_row['srcUrl'] = $sce.trustAsResourceUrl(a_row['url']);//載入頁面$sce.trustAsResourceUrl(a_row['url']);
                        a_row['isShow'] = true;
                    }
                })
                if (l_row == null) {
                    /*執行doQumodal時sender={0}尚未在$scope.quModals中定義！*/
                    swal(ksijsLocalized.angular.doQuModalMsg.format(a_sender), '', 'warning').catch(swal.noop);
                    return;
                }
                //window function開放給子視窗登錄scope
                window.quModalScope = function (a_scope) {
                    l_row.quScope = a_scope; //$scope.quModals[i].quScope = 子視窗
                };
                //增加欄位
                l_arg.oldRow = new Object(); //oldRow用來傳遞欄位  
                l_arg.cancel = false;
                $scope.$broadcast("quModaling", l_arg, a_gridRow);
                //顯示QuModal查詢子視窗 ---------------
                $scope.quModalData = l_arg;
                if (l_arg.cancel) {
                    if (l_arg.message != '')
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }
                var l_zIndex = getWindowLevel();
                l_zIndex = 1050 + l_zIndex;
                showQuModal(l_zIndex)
                if (a_sender == "batchPrintSetting") {
                    $("#printOptionModal").modal("hide");
                }
                //若是已戴入
                if (!isNull(l_row.quScope)) {
                    //不勾選
                    if (!isNull(l_row.quScope.gridMaster.ngGrid)) l_row.quScope.gridMaster.selectAll(false);
                    l_row.quScope.$broadcast("quModalInited", l_arg);
                    if (!l_row.quScope.$$phase) {
                        l_row.quScope.$apply();
                    }
                }
            },
            doShowPrintOption: function ($scope, $event) {
                $scope.ifDirtyAndGo($event, function () {
                    //$("#printOptionModal").modal({
                    //    backdrop: true,
                    //    keyboard: true
                    //});
                    $("#printOptionModal").modal('show');
                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                });
            },
            //判斷是否為必須輸入
            isRequired: function ($scope, a_srcField) {
                if ($scope.master == null) return false;
                if ($scope.status == ksiEnum.status.browse) {
                    return false;
                }

                var l_notNullField = "";
                //不可空白
                l_notNullField = $scope.master.notNullField;
                if (isInArray(a_srcField, l_notNullField))
                    return true;
                //不可空白Scrolled
                l_notNullField = $scope.master.notNullField_Scrolled;
                if (isInArray(a_srcField, l_notNullField))
                    return true;
                return false;
            },
            //判斷是否為必須輸入(明細)for有編輯區模式
            isRequired_D2: function (detail, a_srcField) {
                if (detail == null) return false;
                var l_notNullField = "";
                //不可空白
                l_notNullField = detail.notNullField;
                if (isInArray(a_srcField, l_notNullField))
                    return true;
                //不可空白Scrolled
                l_notNullField = detail.notNullField_Scrolled;
                if (isInArray(a_srcField, l_notNullField))
                    return true;
                return false;
            },
            //判斷是否為必須輸入(明細)
            isRequired_D: function ($scope, a_gridId, a_Row, a_srcField) {
                var l_index = -2; var l_notNullField = "";
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        l_index = $scope.gridDetails[i].dataIndex;
                        l_notNullField = $scope.details[l_index].notNullField;
                        break;
                    }
                }
                if (l_index == -2) {
                    if ($scope.gridMaster.gridId == a_gridId) {
                        if ($scope.master == null) return true;
                        l_index = -1;
                        l_notNullField = $scope.master.notNullField;
                    }
                    else {
                        return false;
                    }
                }

                var l_notNullFields = "";
                //不可空白
                l_notNullFields = l_notNullField;
                if (isInArray(a_srcField, l_notNullFields))
                    return true;
                //不可空白Scrolled
                //執行[不可空白判斷]事件 isRequired----------------
                var l_arg2 = new Object();
                var l_notNullFields2 = [];
                l_arg2.index = l_index;
                l_arg2.oldRow = a_Row;
                l_arg2.fieldName = a_srcField;
                l_arg2.notNullFields = l_notNullFields2;
                $scope.$broadcast('isRequired_D', l_arg2);
                if (isInArray(a_srcField, l_notNullFields2))
                    return true;
                return false;
            },
            //判斷是否為唯讀(明細)
            isReadOnly_D: function ($scope, a_gridId, a_Row, a_srcField) {
                var l_index = -2; var l_noEditField = ""; var l_noEditButInsertField = "";
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        l_index = $scope.gridDetails[i].dataIndex;
                        l_noEditField = $scope.details[l_index].noEditField;
                        l_noEditButInsertField = $scope.details[l_index].noEditButInsertField;
                        break;
                    }
                }
                if (l_index == -2) {
                    if ($scope.gridMaster.gridId == a_gridId) {
                        if ($scope.master == null) return true;
                        l_index = -1;
                        l_noEditField = $scope.master.noEditField;
                        l_noEditButInsertField = $scope.master.noEditButInsertField;
                    }
                    else {
                        // $window.alert('執行isRequired_D時傳入a_gridId找不到對應DetailGrid！');
                        return false;
                    }
                }

                var l_ReadOnlyFields = "";
                //新增狀態
                if (isEmpty(a_Row['ROWSEQ_O'])) {
                    //不可修改
                    l_ReadOnlyFields = l_noEditField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                }//其他狀態
                else {
                    //不可修改，但可新增
                    l_ReadOnlyFields = l_noEditButInsertField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                    //不可修改
                    l_ReadOnlyFields = l_noEditField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                }
                //執行[不可俢改判斷]事件 isRequired----------------
                var l_arg2 = new Object();
                var l_ReadOnlyFields2 = [];
                l_arg2.index = l_index;
                l_arg2.oldRow = a_Row;
                l_arg2.fieldName = a_srcField;
                l_arg2.readOnlyFields = l_ReadOnlyFields2;
                l_arg2.allReadOnly = false;
                $scope.$broadcast('isReadOnly_D', l_arg2);
                //全部唯讀
                if (l_arg2.allReadOnly) {
                    return true;
                } else {
                    if (isInArray(a_srcField, l_ReadOnlyFields2))
                        return true;
                    return false;
                }
            },
            //判斷是否為唯讀(左Grid右編輯區模式)
            isReadOnly_D2: function (detail, a_Row, a_srcField) {
                var l_index = -2; var l_noEditField = ""; var l_noEditButInsertField = "";
                if (detail == null) return true;
                l_noEditField = detail.noEditField;
                l_noEditButInsertField = detail.noEditButInsertField;

                var l_ReadOnlyFields = "";
                //新增狀態
                if (isEmpty(a_Row['ROWSEQ_O'])) {
                    //不可修改
                    l_ReadOnlyFields = l_noEditField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                }//其他狀態
                else {
                    //不可修改，但可新增
                    l_ReadOnlyFields = l_noEditButInsertField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                    //不可修改
                    l_ReadOnlyFields = l_noEditField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                }
                //執行[不可俢改判斷]事件 isRequired----------------
                var l_arg2 = new Object();
                var l_ReadOnlyFields2 = [];
                l_arg2.index = l_index;
                l_arg2.oldRow = a_Row;
                l_arg2.fieldName = a_srcField;
                l_arg2.readOnlyFields = l_ReadOnlyFields2;
                l_arg2.allReadOnly = false;
                $scope.$broadcast('isReadOnly_D2', l_arg2);
                //全部唯讀
                if (l_arg2.allReadOnly) {
                    return true;
                } else {
                    if (isInArray(a_srcField, l_ReadOnlyFields2))
                        return true;
                    return false;
                }
            },
            //判斷是否為唯讀(無Grid模式)
            isReadOnly_D3: function ($scope, detail, a_srcField) {
                var l_index = -2; var l_noEditField = ""; var l_noEditButInsertField = "";
                if (detail == null) return true;
                l_noEditField = detail.noEditField;
                l_noEditButInsertField = detail.noEditButInsertField;

                var l_ReadOnlyFields = "";
                //新增狀態
                if ($scope.status == ksiEnum.status.insert) {
                    //不可修改
                    l_ReadOnlyFields = l_noEditField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                }//其他狀態
                else {
                    //不可修改，但可新增
                    l_ReadOnlyFields = l_noEditButInsertField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                    //不可修改
                    l_ReadOnlyFields = l_noEditField;
                    if (isInArray(a_srcField, l_ReadOnlyFields))
                        return true;
                }

                return false;
            },
            //--新增 doInsert ----新增事件
            doInsert: function ($scope, e) {
                $scope.ifDirtyAndGo(e, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                    $scope.gridMaster.selectAll(false);

                    var l_arg = new Object();
                    l_arg.message = '';
                    l_arg.cancel = false;
                    $scope.$broadcast('Inserting', l_arg);
                    if (l_arg.cancel) {
                        if (l_arg.message != '')
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }

                    //newRow for Insert
                    $scope.editRow = newRow($scope.master.emptyRow);
                    $scope.setStatus(ksiEnum.status.insert);
                    //執行捲動事件 scrolled ----------------
                    $scope.onScrolled($scope.editRow);
                    //執行新增後事件 Inserted----------------
                    var l_arg2 = new Object();
                    l_arg2.oldRow = null;
                    l_arg2.newRow = $scope.editRow;
                    l_arg2.isFocusFirst = true;
                    if (isMobileCheck()) {
                        l_arg2.isFocusFirst = false;
                    }
                    $scope.$broadcast('inserted', l_arg2);
                    //tab的處理
                    $('#tabMaster a:first').tab('show');
                    $('#tabDetail a:first').tab('show');
                    //多檔，明細的處理
                    if ($scope.details.length > 0) {
                        $scope.doRefreshDetail(null);
                    }

                    //是否focus到第一項
                    if (l_arg2.isFocusFirst)
                        setFocusFirst('M');

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                });

                //$scope.$broadcast('inserted_details', l_arg2); //20150311新增 for沒有grid的明細檔初始用
            },
            //--新增 doInsertBatch ----新增事件(批次程式_Q)
            doInsertBatch: function ($scope) {
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;
                $scope.$broadcast('inserting', l_arg);
                if (l_arg.cancel) {
                    if (l_arg.message != '')
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }
                //newRow for Insert
                var l_newRow = newRow($scope.master.emptyRow);
                setNewRowId(l_newRow, $scope.masterData);
                $scope.curRowId = l_newRow["ROWSEQ"];
                //$scope.masterData.push(l_newRow);
                $scope.masterData.unshift(l_newRow);
                //$scope.masterData.unshift(a_data.curRow);
                $scope.refreshGridData($scope.curRowId);
                //執行新增後事件 Inserted----------------
                var l_arg2 = new Object();
                l_arg2.oldRow = null;
                l_arg2.newRow = l_newRow;
                $scope.$broadcast('inserted', l_arg2);
                //tab的處理
                $('#tabMaster a:first').tab('show');
                $('#tabDetail a:first').tab('show');
            },
            //主檔多筆複製
            doBatchCopy: function ($scope) {

                var l_noCopyField = nvl($scope.master.noCopyField, []);
                l_noCopyField = l_noCopyField.concat(["ROWSEQ_O", "ROWSEQ", "UPD_NO", "UPD_DATE", "CRT_NO", "CRT_DATE"]);

                angular.forEach($scope.curRow, function (l_row) {
                    var l_newRow = newRow($scope.master.emptyRow);
                    copyValueWithExec(l_newRow, l_row, l_noCopyField);
                    setNewRowId(l_newRow, $scope.masterData);
                    $scope.masterData.unshift(l_newRow);
                });

                $scope.masterForm.$setDirty();
            },
            //刪除多筆主檔
            doDelMultiRow: function ($scope) {

                var l_arg = new Object();
                l_arg.status = $scope.status;
                l_arg.alertMessage = ksijsLocalized.angular.doDelMutiDetailRowConfirmMsg;
                l_arg.message = '';
                l_arg.cancel = false;
                //執行[主檔多筆刪除前]事件 multiDeleting ---------------
                $scope.$broadcast('multiDeleting', l_arg);

                if (l_arg.cancel) {
                    if (l_arg.message)
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }

                var l_delRows = $scope.curRow;
                if (l_delRows.length < 1) {
                    /*無資料可供刪除！*/
                    swal(ksijsLocalized.angular.doDelMutiDetailRowMsg, '', 'warning').catch(swal.noop);
                    return;
                }

                swal({
                    /*確定刪除多筆資料！*/
                    title: l_arg.alertMessage,
                    text: "",
                    type: 'warning',
                    showCancelButton: true
                }).then(function () {
                    //從後面刪
                    var l_srcRows = $scope.masterData;
                    for (var i = l_srcRows.length - 1; i >= 0; i--) {
                        var l_rowId = l_srcRows[i]["ROWSEQ"];
                        for (var l_row in l_delRows) {
                            if (l_delRows[l_row]["ROWSEQ"] == l_rowId) {
                                //clear selected
                                //$scope.gridDetails[a_index].selectItem(i, false);
                                l_srcRows.splice(i, 1);
                            }
                        }
                    }
                    //設定form為改修改
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setDirty(); }
                    //clear selected
                    $scope.gridMaster.selectAll(false);
                    var l_gridId = $scope.gridMaster.ngGrid.gridId;
                    unCheckGridAllSelected(l_gridId);

                    //執行[主檔多筆刪除後]事件 multiDeleted ---------------
                    var l_arg = new Object();
                    l_arg.status = $scope.status;
                    $scope.$broadcast('multiDeleted', l_arg);

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }

                    /*資料已刪除！*/
                    swal(ksijsLocalized.angular.doDeletedMsg, '', 'success').catch(swal.noop);
                }, function () { })



            },
            //--新增明細 doInsDetailRow ----明細新增事件
            doInsDetailRow: function ($scope, a_index) {
                //執行[明細新增前]事件 detailInserting ---------------
                var l_arg = new Object();
                l_arg.index = a_index;
                l_arg.status = $scope.status;
                l_arg.message = '';
                l_arg.cancel = false;
                $scope.$broadcast('detailInserting', l_arg);
                if (l_arg.cancel) {
                    if (l_arg.message)
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }
                //newRow for detail Insert Insert

                var dataIndex = $scope.gridDetails[a_index].dataIndex;

                var l_newRow = newRow($scope.details[dataIndex].emptyRow);
                setNewRowId(l_newRow, $scope.detailsData[dataIndex]);
                $scope.curRowId_D[dataIndex] = l_newRow["ROWSEQ"];
                $scope.detailsData[dataIndex].push(l_newRow);
                //設定form為改修改
                if (!isNull($scope.masterForm)) { $scope.masterForm.$setDirty(); }
                //清空選擇
                var l_grid = $scope.gridDetails[a_index];
                //  this.clearDetailSelected($scope, a_index);
                // var l_index = $scope.detailsData[a_index].length - 1;
                //Selected Row沒用
                // $scope.gridDetails[a_index].selectRow(l_index, true);
                // var l_gridId = $scope.gridDetails[a_index].ngGrid.gridId;
                // setFocusGridRow(l_gridId);
                //--end Selected Row
                //this.scroll2RowIndex($scope.gridDetails[a_index], l_index);
                //執行明細新增後事件 detail Insert----------------
                var l_arg2 = new Object();
                l_arg2.index = a_index;
                l_arg2.oldRow = null;
                l_arg2.newRow = l_newRow;
                $scope.$broadcast('detailInserted', l_arg2);
                return l_newRow;
            },
            //刪除多筆明細
            doDelMutiDetailRow: function ($scope, a_index) {

                var l_arg = new Object();
                l_arg.index = a_index;
                l_arg.status = $scope.status;
                l_arg.alertMessage = ksijsLocalized.angular.doDelMutiDetailRowConfirmMsg;
                l_arg.message = '';
                l_arg.cancel = false;
                //執行[明細多筆刪除前]事件 multiDetailDeleting ---------------
                $scope.$broadcast('multiDetailDeleting', l_arg);

                if (l_arg.cancel) {
                    if (l_arg.message)
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }

                var l_delRows = $scope.detailsSelected[a_index];
                if (l_delRows.length < 1) {
                    /*無資料可供刪除！*/
                    swal(ksijsLocalized.angular.doDelMutiDetailRowMsg, '', 'warning').catch(swal.noop);
                    return;
                }

                swal({
                    /*確定刪除多筆資料！*/
                    title: l_arg.alertMessage,
                    text: "",
                    type: 'warning',
                    showCancelButton: true
                }).then(function () {
                    var dataIndex = $scope.gridDetails[a_index].dataIndex;
                    //從後面刪
                    var l_srcRows = $scope.detailsData[dataIndex];
                    for (var i = l_srcRows.length - 1; i >= 0; i--) {
                        var l_rowId = l_srcRows[i]["ROWSEQ"];
                        for (var l_row in l_delRows) {
                            if (l_delRows[l_row]["ROWSEQ"] == l_rowId) {
                                //clear selected
                                //$scope.gridDetails[a_index].selectItem(i, false);
                                l_srcRows.splice(i, 1);
                            }
                        }
                    }
                    //設定form為改修改
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setDirty(); }
                    //clear selected
                    $scope.gridDetails[a_index].selectAll(false);
                    var l_gridId = $scope.gridDetails[a_index].ngGrid.gridId;
                    unCheckGridAllSelected(l_gridId);

                    //執行[明細多筆刪除後]事件 multiDetailDeleted ---------------
                    var l_arg = new Object();
                    l_arg.index = a_index;
                    l_arg.status = $scope.status;
                    $scope.$broadcast('multiDetailDeleted', l_arg);

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                    /*資料已刪除！*/
                    swal(ksijsLocalized.angular.doDeletedMsg, '', 'success').catch(swal.noop);
                }, function () { })



            },
            //--修改 doEdit ----修改事件
            doEdit: function ($scope, a_row) {
                if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                $scope.curRowId = a_row["ROWSEQ"];
                $scope.editRow = copyRow(a_row);
                $scope.setStatus(ksiEnum.status.edit);

                //執行捲動事件 scrolled---------------
                $scope.onScrolled($scope.editRow);
                $scope.masterDelta.oldRow = copyRow(a_row);//存舊值

                //執行修改後事件 edited----------------
                var l_arg2 = new Object();
                l_arg2.oldRow = $scope.masterDelta.oldRow;
                l_arg2.newRow = $scope.editRow;
                l_arg2.isFocusFirst = true;
                if (isMobileCheck()) {
                    l_arg2.isFocusFirst = false;
                }
                $scope.$broadcast('edited', l_arg2);

                //多檔，明細的處理
                if ($scope.details.length > 0) {
                    $scope.doRefreshDetail($scope.masterDelta.oldRow);
                }
                //tab的處理
                $('#tabMaster a:first').tab('show');
                //$('#tabMaster0 a:first').tab('show');
                $('#tabDetail a:first').tab('show');

                //是否focus到第一項
                if (l_arg2.isFocusFirst)
                    setFocusFirst('M');
            },
            //Scroll to selected item
            scroll2Row: function (a_grid) {
                //Scroll to selected item
                var l_grid = a_grid.ngGrid;
                if (isNull(l_grid)) { return; }
                if (l_grid.data.length <= 10) { return; }
                var l_index = l_grid.data.indexOf(a_grid.selectedItems[0]);
                if (l_index == -1) { return; }
                var l_indexMap = l_grid.rowMap[l_index];
                //Scroll to End item
                if (l_indexMap == l_grid.data.length - 1) {
                    this.scroll2EndRow(a_grid, false);
                }
                else {
                    var l_index2 = Math.max(0, (l_grid.rowMap[l_index] - 6));//置中
                    l_grid.$viewport.scrollTop(l_index2 * l_grid.config.rowHeight);
                }
            },
            //Scroll to selected item
            scroll2RowIndex: function (a_grid, a_index) {
                //Scroll to selected item
                var l_grid = a_grid.ngGrid;
                if (isNull(l_grid)) { return; }
                if (l_grid.data.length <= 10) { return; }
                var l_index = a_index;
                if (l_index == -1) { return; }
                var l_indexMap = l_grid.rowMap[l_index];
                //Scroll to End item
                if (l_indexMap == l_grid.data.length - 1) {
                    this.scroll2EndRow(a_grid, false);
                }
                else {
                    var l_index2 = Math.max(0, (l_grid.rowMap[l_index] - 6));//置中
                    l_grid.$viewport.scrollTop(l_index2 * l_grid.config.rowHeight);
                }
            },
            //Scroll to End item
            scroll2EndRow: function (a_grid, a_isFocus) {
                //Scroll to End item
                var l_grid = a_grid.ngGrid;
                if (isNull(l_grid)) { return; }
                var l_top = (l_grid.data.length - 1) * l_grid.config.rowHeight;
                $timeout(function () {
                    l_grid.$viewport.scrollTop(l_top);
                    //a_grid.$gridScope.adjustScrollTop(l_top, true);
                    if (a_isFocus) {
                        var l_row = a_grid.$gridScope.renderedRows[a_grid.$gridScope.renderedRows.length - 1];
                        // console.log(l_row);
                        setFocusFirstByRow(l_row);
                    }
                }, 0);
            },
            //使Grid Row Select的focus()
            setFocusRowFirst: function (a_grid, a_rowIndex) {
                var l_row = a_grid.$gridScope.renderedRows[a_rowIndex];
                setFocusFirstByRow(l_row);
            },
            clearSortInfo: function ($scope) {
                $scope.searchData.sortFields = [];
                $scope.searchData.sortDirections = [];
                $scope.sortInfo.fields = [];
                $scope.sortInfo.columns = [];
                $scope.sortInfo.directions = [];
                /*
                l_grid.ngGrid.config.sortInfo = { fields: [], columns: [], directions: [] };
                */
                var l_grid = $scope.gridMaster;
                angular.forEach(l_grid.ngGrid.lastSortedColumns, function (c) {
                    c.sortPriority = null;
                    c.sortDirection = "";
                });
                l_grid.ngGrid.lastSortedColumns = [];
            },
            clearSortInfo_D: function ($scope, a_grid) {
                var l_gi = this.findGridDetailIndex($scope, a_grid.gridId);
                $scope.sortInfo_D[l_gi].fields = [];
                $scope.sortInfo_D[l_gi].columns = [];
                $scope.sortInfo_D[l_gi].directions = [];
                // a_grid.ngGrid.config.sortInfo = { fields: [], columns: [], directions: [] };
                angular.forEach(a_grid.ngGrid.lastSortedColumns, function (c) {
                    c.sortPriority = null;
                    c.sortDirection = "";
                });
                a_grid.ngGrid.lastSortedColumns = [];
            },
            //Grid Double Click
            gridDblClickHandler: function ($scope, a_row, $event) {
                $scope.ifDirtyAndGo($event, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }

                    if (nvl($window._Layout, 'M') == '_Q') return;
                    if ($scope.gridMaster.ngGrid.data.length <= 0) return;
                    $scope.doEdit(a_row);

                    var l_row = $scope.editRow;
                    var l_rowId = l_row["ROWSEQ"];
                    var l_index = indexOfRowId(l_rowId, $scope.masterData);

                    $scope.gridMaster.selectItem(l_index, true);
                    if ($scope.panelGridMaster != null) {
                        $scope.panelGridMaster.selectItem(l_index, true);
                    }

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                });
            },
            doRemoveRow: function ($scope, $event, a_sender) {
                var a_myLib = this;

                //取得最近的nearRowId
                var l_gridId = a_sender.$parent.$parent.gridId;
                var l_rowIndex = a_sender.row.rowIndex;
                var l_gridIndex = a_myLib.findGridDetailIndex($scope, l_gridId);
                var l_gridDetail = $scope.gridDetails[l_gridIndex];
                //執行[明細刪除前]事件 detailDeleting ---------------
                var l_arg = new Object();
                l_arg.index = l_gridIndex;
                l_arg.status = $scope.status;
                l_arg.oldRow = a_sender.row.entity;
                l_arg.alertMessage = ksijsLocalized.angular.doRemoveRowMsg;
                l_arg.message = '';
                l_arg.cancel = false;

                /*使用$q，當detailDeleting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function () {
                    if (l_arg.cancel) {
                        if (l_arg.message)
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }

                    var l_rowMapIndex = rowMapReverse(l_gridDetail.ngGrid.rowMap, l_rowIndex);
                    var l_nearRowId = getNearRowIdWithMap($scope.detailsData[l_gridIndex][l_rowMapIndex], $scope.detailsData[l_gridIndex], l_gridDetail.ngGrid.rowMap);
                    $scope.curRowId_D[l_gridIndex] = $scope.detailsData[l_gridIndex][0]["ROWSEQ"];
                    if (l_nearRowId == $scope.curRowId_D[l_gridIndex]) { l_nearRowId = 0; }
                    $scope.curRowId_D[l_gridIndex] = l_nearRowId;
                    //正式刪除
                    a_myLib.doDelDetailRowOne($scope, l_gridId, a_sender.row.entity);
                    //執行[明細刪除後]事件 detailDeleted ---------------
                    var l_arg2 = new Object();
                    l_arg2.index = l_gridIndex;
                    l_arg2.status = $scope.status;
                    $scope.$broadcast('detailDeleted', l_arg2);
                    $scope.$broadcast('doSumDetail', l_arg2);

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                });

                swal({
                    /*確定刪除資料？*/
                    title: l_arg.alertMessage,
                    text: "",
                    type: 'warning',
                    showCancelButton: true
                }).then(function () {
                    $scope.$broadcast('detailDeleting', l_arg);
                    if (l_arg.async == false) {
                        l_arg.defer.resolve(l_arg);
                    }
                }, function () { });

                $event.stopPropagation();//防止執行row click
            },
            doRemoveRowBatch: function ($scope, $event, a_sender) {
                var a_myLib = this;
                swal({
                    title: ksijsLocalized.angular.doRemoveRowMsg,
                    text: "",
                    type: 'warning',
                    showCancelButton: true
                }).then(function () {
                    //取得最近的nearRowId
                    var l_gridId = a_sender.$parent.$parent.gridId;
                    var l_rowIndex = a_sender.row.rowIndex;
                    //執行[刪除前]事件 deleting ---------------
                    var l_arg = new Object();
                    l_arg.status = $scope.status;
                    l_arg.oldRow = a_sender.row.entity;
                    l_arg.message = '';
                    l_arg.cancel = false;
                    $scope.$broadcast('deleting', l_arg);
                    if (l_arg.cancel) {
                        if (l_arg.message != '')
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }

                    var l_rowMapIndex = rowMapReverse($scope.gridMaster.ngGrid.rowMap, l_rowIndex);
                    var l_nearRowId = getNearRowIdWithMap($scope.masterData[l_rowMapIndex], $scope.masterData, $scope.gridMaster.ngGrid.rowMap);
                    $scope.curRowId = $scope.masterData[0]["ROWSEQ"];
                    //若是第1筆
                    if (l_nearRowId == $scope.curRowId) { l_nearRowId = 0; }
                    $scope.nearRowId = l_nearRowId;
                    //正式刪除
                    a_myLib.doDelRowOne($scope, a_sender.row.entity);
                    //執行[明細刪除後]事件 detailDeleted ---------------
                    var l_arg = new Object();
                    l_arg.status = $scope.status;
                    $scope.$broadcast('deleted', l_arg);

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                }, function () { });
                $event.stopPropagation();//防止執行row click
            },
            doDelDetailRowOne: function ($scope, a_gridId, a_row) {
                //找到Row在實際資料位置
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        //var l_index = rowMapReverse($scope.gridDetails[i].ngGrid.rowMap, a_index);
                        var l_index = indexOfRow(a_row, $scope.detailsData[i]);
                        $scope.gridDetails[i].selectItem(l_index, false);
                        var dataIndex = $scope.gridDetails[i].dataIndex;
                        $scope.detailsData[dataIndex].splice(l_index, 1);
                    }
                }
                //設定form為改修改
                if (!isNull($scope.masterForm)) { $scope.masterForm.$setDirty(); }
            },
            doDelRowOne: function ($scope, a_row) {
                //找到Row在實際資料位置
                var l_index = indexOfRow(a_row, $scope.masterData);
                $scope.gridMaster.selectItem(l_index, false);
                $scope.masterData.splice(l_index, 1);
                $scope.refreshGridData($scope.nearRowId);//focus到刪除資料的上一筆
                //設定form為改修改
                if (!isNull($scope.masterForm)) { $scope.masterForm.$setDirty(); }
            },
            doCopy: function ($scope, e) {
                $scope.ifDirtyAndGo(e, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }

                    var l_arg = new Object();
                    l_arg.message = '';
                    l_arg.cancel = false;

                    /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                                若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                    l_arg.defer = $q.defer();
                    l_arg.async = false;
                    l_arg.defer.promise.then(function (data) {
                        if (l_arg.cancel) {
                            if (l_arg.message != '')
                                swal(l_arg.message, '', 'warning').catch(swal.noop);
                            return;
                        }

                        //newRow for Insert
                        //處理主檔
                        var l_editRow_O = $scope.editRow;
                        var l_noCopyField = nvl($scope.master.noCopyField, []);
                        l_noCopyField = l_noCopyField.concat(["ROWSEQ_O", "ROWSEQ", "UPD_NO", "UPD_DATE", "CRT_NO", "CRT_DATE"]);
                        $scope.editRow = newRow($scope.master.emptyRow);
                        copyValueWithExec($scope.editRow, l_editRow_O, l_noCopyField);

                        //處理明細
                        if ($scope.details.length > 0) {
                            var l_noCopyField_D = [];

                            for (var i = 0; i < $scope.details.length; i++) {
                                var l_noCopyField_D = nvl($scope.details[i].noCopyField, []);
                                l_noCopyField_D = l_noCopyField_D.concat(["ROWSEQ_O", "UPD_NO", "UPD_DATE", "CRT_NO", "CRT_DATE"]);

                                angular.forEach($scope.detailsData[i], function (l_row) {
                                    for (var l_key in l_row) {
                                        if (isInArray(l_key, l_noCopyField_D))
                                            l_row[l_key] = null;
                                    }
                                });
                            }
                        }

                        $scope.setStatus(ksiEnum.status.insert);
                        //執行捲動事件 scrolled ----------------
                        $scope.onScrolled($scope.editRow);

                        //執行新增後事件 Inserted----------------
                        var l_arg2 = new Object();
                        l_arg2.oldRow = null;
                        l_arg2.newRow = $scope.editRow;
                        l_arg2.details = $scope.details;
                        l_arg2.isFocusFirst = true;

                        /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                                若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                        l_arg2.defer = $q.defer();
                        l_arg2.async = false;
                        l_arg2.defer.promise.then(function (data) {
                            //tab的處理
                            $('#tabMaster a:first').tab('show');
                            $('#tabDetail a:first').tab('show');

                            if (l_arg2.isFocusFirst)
                                setFocusFirst('M');

                            if (!$scope.$$phase) {
                                $scope.$apply();
                            }
                        });

                        //執行[複製後]事件 copyed ---------------
                        $scope.$broadcast('copyed', l_arg2);

                        if (l_arg2.async == false) {
                            l_arg2.defer.resolve();
                        }
                    });

                    //執行[複製前]事件 copying ---------------
                    $scope.$broadcast('copying', l_arg);

                    if (l_arg.async == false) {
                        l_arg.defer.resolve();
                    }
                });
            },
            doCopyRow: function ($scope, $event, a_sender) {
                var l_gridId = a_sender.$parent.$parent.gridId;
                var l_gridIndex = this.findGridDetailIndex($scope, l_gridId);
                var myLib = this;
                var l_arg = new Object();
                l_arg.index = l_gridIndex;
                l_arg.oldRow = a_sender.row.entity
                l_arg.message = '';
                l_arg.cancel = false;
                /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                                若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function (data) {
                    if (l_arg.cancel) {
                        if (l_arg.message)
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }
                    var l_newRow = myLib.doCopyDetailRowOne($scope, a_sender.$parent.$parent.gridId, a_sender.row.entity);
                    //執行明細[複製後]事件 detailCopyed ---------------
                    var l_arg2 = new Object();
                    l_arg2.index = l_gridIndex;
                    l_arg2.oldRow = a_sender.row.entity;
                    l_arg2.newRow = l_newRow;
                    $scope.$broadcast('detailCopyed', l_arg2);
                    $scope.$broadcast('doSumDetail', l_arg2);
                    //$scope.doDelDetailRowOne(this.$parent.$parent.gridId, this.row.rowIndex);
                    $event.stopPropagation();//防止執行row click
                });

                //執行明細[複製前]事件 detailCopying ---------------
                $scope.$broadcast('detailCopying', l_arg);
                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }
            },
            doCopyDetailRowOne: function ($scope, a_gridId, a_srcRow) {
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        var l_newRow = this.doInsDetailRow($scope, i);
                        var l_noCopyField = nvl($scope.details[i].noCopyField, []);
                        l_noCopyField = l_noCopyField.concat(["ROWSEQ_O", "ROWSEQ", "UPD_NO", "UPD_DATE", "CRT_NO", "CRT_DATE"]);
                        copyValueWithExec(l_newRow, a_srcRow, l_noCopyField);
                        return l_newRow;
                    }
                }
            },
            //設定Grid的SelectRow
            //.ngGrid.rowMap 為.ngGrid.Data跟.ngGrid.filteredRows的對照表
            selectByRowId: function ($scope, a_DataSrc, a_rowId) {
                angular.forEach(a_DataSrc, function (a_row, a_index) {
                    if (a_row["ROWSEQ"] == a_rowId) {
                        $scope.gridMaster.selectRow($scope.gridMaster.ngGrid.rowMap[a_index], true);
                        return;
                    }
                })
            },
            //設定Grid的SelectRow
            //.ngGrid.rowMap 為.ngGrid.Data跟.ngGrid.filteredRows的對照表
            selectByRowId_D: function ($scope, a_DataSrc, a_rowId, a_grid) {
                angular.forEach(a_DataSrc, function (a_row, a_index) {
                    if (a_row["ROWSEQ"] == a_rowId) {
                        a_grid.selectRow(a_grid.ngGrid.rowMap[a_index], true);
                        return;
                    }
                })
            },
            disSelectByRowId_D: function ($scope, a_DataSrc, a_rowId, a_grid) {
                angular.forEach(a_DataSrc, function (a_row, a_index) {
                    if (a_row["ROWSEQ"] == a_rowId) {
                        a_grid.selectRow(a_grid.ngGrid.rowMap[a_index], false);
                        return;
                    }
                })
            },
            setGridUI: function (a_grid, a_isMultiSelect) {
                if (!a_isMultiSelect) {
                    /*選取*/
                    a_grid.columnDefs.unshift({ field: "", displayName: ksijsLocalized.angular.setGridUIMsg, width: '48px', pinnable: false, pinned: true, sortable: false, resizable: false, groupable: false, cellTemplate: getCellTemplate_GetRow() });
                }
                else {
                    a_grid.multiSelect = true;
                    a_grid.showSelectionCheckbox = true;
                    a_grid.selectWithCheckboxOnly = true;
                    a_grid.pinSelectionCheckbox = true;
                }
            },
            setGridMasterUI: function ($scope) {
                //if (nvl($window._Layout, 'M') != '_Q') return;
                if ($scope.isQuModal) {
                    $scope.setGridUI($scope.gridMaster, $scope.isMultiSelect);
                    if (!$scope.isMultiSelect) {
                        //grid double click
                        $scope.gridMaster.dblClickFn = $scope.doGetRow_dblClick;
                    }
                }
            },
            newArg_Callback: function ($scope) {
                var l_arg = new Object();
                l_arg.sender = $scope.progNo.toUpperCase();
                l_arg.dst = $scope.mScopeData.sender;
                l_arg.cancel = false;
                l_arg.rows = [];
                l_arg.oldRow = null;
                return l_arg;
            },
            //子查詢選取
            doGetRow: function ($scope, $event, a_sender) {
                var l_arg = this.newArg_Callback($scope);
                l_arg.oldRow = a_sender.row.entity;
                /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function () {
                    if (l_arg.cancel) {
                        $event.stopPropagation();//防止執行row click
                        return;
                    }
                    //將結果回傳給主視窗
                    /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                    l_arg.defer = $q.defer();
                    l_arg.async = false;
                    l_arg.defer.promise.then(function () {
                        if (!$scope.mScope.$$phase) {
                            $scope.mScope.$apply();
                        }
                        hideQuModal();
                        $event.stopPropagation();//防止執行row click
                    });
                    $scope.mScope.$broadcast("quModalCallbacked", l_arg);
                    if (l_arg.async == false) {
                        l_arg.defer.resolve();
                    }
                });
                $scope.$broadcast("quModalCallbacking", l_arg);
                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }
            },
            //子查詢選取-double click
            doGetRow_dblClick: function ($scope, a_row) {
                var l_arg = this.newArg_Callback($scope);
                l_arg.oldRow = a_row;
                /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function () {
                    if (l_arg.cancel) {
                        $event.stopPropagation();//防止執行row click
                        return;
                    }
                    //將結果回傳給主視窗
                    /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                    l_arg.defer = $q.defer();
                    l_arg.async = false;
                    l_arg.defer.promise.then(function () {
                        if (!$scope.mScope.$$phase) {
                            $scope.mScope.$apply();
                        }
                        hideQuModal();
                    });
                    $scope.mScope.$broadcast("quModalCallbacked", l_arg);
                    if (l_arg.async == false) {
                        l_arg.defer.resolve();
                    }
                });
                $scope.$broadcast("quModalCallbacking", l_arg);
                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }
            },
            doGetMultiRow: function ($scope, $event) {
                var l_arg = this.newArg_Callback($scope);
                l_arg.rows = $scope.gridMaster.selectedItems;
                /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function () {
                    if (l_arg.cancel) {
                        $event.stopPropagation();//防止執行row click
                        return;
                    }
                    //將結果回傳給主視窗
                    /*使用$q，當posting中使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                    若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                    l_arg.defer = $q.defer();
                    l_arg.async = false;
                    l_arg.defer.promise.then(function () {
                        if (!$scope.mScope.$$phase) {
                            $scope.mScope.$apply();
                        }
                        hideQuModal();
                    });
                    $scope.mScope.$broadcast("quModalCallbacked", l_arg);
                    if (l_arg.async == false) {
                        l_arg.defer.resolve();
                    }
                });
                $scope.$broadcast("quModalCallbacking", l_arg);
                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }
            },
            doModalClose: function ($scope, $event) {
                var l_arg = this.newArg_Callback($scope);
                l_arg.name = "";
                //決定參數
                $scope.$broadcast("quModalCloseing", l_arg);
                if (l_arg.cancel) {
                    $event.stopPropagation();//防止執行row click
                    return;
                }
                //將結果回傳給主視窗
                $scope.mScope.$broadcast("quModalCloseed", l_arg);
                if (!$scope.mScope.$$phase) {
                    $scope.mScope.$apply();
                }
                hideQuModal();
                $event.stopPropagation();//防止執行row click
            },
            //Grid Select/CheckBox Value Change
            onCellSelectChanged2: function ($scope, e, a_gridId, a_Row, a_srcField) {
                if ($scope.master == null) return false;
                var l_index = -1;
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        l_index = i;
                        break;
                    }
                }
                //if (l_index == -1) {
                // $window.alert('執行isRequired_D時傳入a_gridId找不到對應DetailGrid！');
                //  return false;
                //}
                //執行[Grid Cell欄位值改變]事件 cellChanged----------------
                var l_arg2 = new Object();
                //var l_id = a_gridId+'_'+a_srcField+'_'+{{$parent.$index}};
                //l_arg2.sender = 
                l_arg2.index = l_index;
                l_arg2.oldRow = a_Row;
                l_arg2.fieldName = a_srcField;
                l_arg2.oldValue = $scope.oldValue;
                l_arg2.newValue = a_Row[a_srcField];
                l_arg2.isValueError = false;
                $scope.$broadcast('cellChanged', l_arg2);
                if (!$scope.$$phase) {
                    $scope.$apply();
                }
                return;
            },
            //Grid Select/CheckBox Value Change
            onCellSelectChanged: function ($scope, e, a_gridId, a_Row, a_srcField) {
                //e=ng-row
                var a_gridId = e.$parent.$parent.gridId;
                var l_index = -1;
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        l_index = i;
                        break;
                    }
                }
                //if (l_index == -1) {
                // $window.alert('執行isRequired_D時傳入a_gridId找不到對應DetailGrid！');
                //  return false;
                //}
                //執行[Grid Cell欄位值改變]事件 cellChanged----------------
                var l_arg2 = new Object();
                var l_id = a_gridId + '_' + e.col.field + '_' + e.$index;
                l_arg2.sender = $('#' + l_id);
                l_arg2.index = l_index;
                l_arg2.oldRow = e.row.entity;
                l_arg2.fieldName = e.col.field;
                l_arg2.newValue = l_arg2.oldRow[l_arg2.fieldName];
                //ng-change只有change時會觸發，故以下判斷會有問題
                //if (nvl(l_arg2.newValue, '') == nvl($scope.oldValue, ''))
                //{ return; }
                l_arg2.oldValue = $scope.oldValue;
                l_arg2.scope = e.$parent;
                l_arg2.isValueError = false;
                $scope.$broadcast('cellChanged', l_arg2);
                if (!$scope.$$phase) {
                    $scope.$apply();
                }
                return;
            },
            //Grid Cell離開事件，同onBlur, ng-gird大量資料時onBlur取用newValue有問題，建議使用onChangeGridCell
            onNgGridEventEndCellEdit: function ($scope, e) {
                //取得row
                var a_gridId = e.targetScope.$parent.$parent.gridId;
                var l_index = -1;
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        l_index = i;
                        break;
                    }
                }
                //  if (l_index == -1) {
                //      return;
                //  }
                //執行[Grid Cell欄位值改變]事件 cellChanged----------------
                var l_arg2 = new Object();
                var l_id = a_gridId + '_' + e.targetScope.col.field + '_' + e.targetScope.$parent.$index;
                l_arg2.sender = $('#' + l_id);
                l_arg2.index = l_index;
                l_arg2.oldRow = e.targetScope.row.entity;
                l_arg2.fieldName = e.targetScope.col.field;
                //以下取用newValue有問題
                // l_arg2.newValue = l_arg2.oldRow[l_arg2.fieldName];
                l_arg2.newValue = l_arg2.sender.val();
                if (nvl(l_arg2.newValue, '') == nvl($scope.oldValue, '')) {
                    //$log.log('oldValue =  newValue');
                    //$log.log('newValue' + l_arg2.newValue.toString());
                    //$log.log('oldValue' + $scope.oldValue.toString());
                    return;
                }
                l_arg2.oldValue = $scope.oldValue;
                l_arg2.scope = e.targetScope;
                $(l_arg2.sender).removeAttr("ValueError");
                //$broadcast
                $scope.$broadcast('cellChanged', l_arg2);
                if (!$scope.$$phase) {
                    $scope.$apply();
                }
                return;
            },
            //未使用，Grid Cell離開事件，同onBlur, ng-gird大量資料時onBlur取用newValue有問題，建議使用onChangeGridCell
            onBlurGridCell: function ($scope, a_grid, a_row_Entity, a_col_Name, a_value, e) {
                //取得row
                var l_gridId = a_grid.gridId;
                var l_index = -1;
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == l_gridId) {
                        l_index = i;
                        break;
                    }
                }
                //  if (l_index == -1) {
                //      return;
                //  }
                //執行[Grid Cell欄位值改變]事件 cellChanged----------------
                var l_arg2 = new Object();
                //var l_id = a_gridId + '_' + a_col_Name + '_' + a_index;
                l_arg2.sender = e.delegateTarget;//$('#' + l_id);
                l_arg2.index = l_index;
                l_arg2.oldRow = a_row_Entity;
                l_arg2.fieldName = a_col_Name;
                l_arg2.newValue = l_arg2.oldRow[l_arg2.fieldName]; //a_value; //e.delegateTarget.value;
                //$log.log('target' + e.delegateTarget.id);
                //l_arg2.newValue = a_value;
                if (nvl(l_arg2.newValue, '') == nvl($scope.oldValue, '')) {
                    $log.log('oldValue =  newValue');
                    $log.log('GOO_NO =' + a_row_Entity['GOO_NO'].toString());
                    $log.log('newValue' + l_arg2.newValue.toString());
                    $log.log('targetValue' + e.delegateTarget.value.toString());
                    $log.log('oldValue' + $scope.oldValue.toString());
                    return;
                }
                l_arg2.oldValue = $scope.oldValue;
                l_arg2.scope = a_grid;
                $(l_arg2.sender).removeAttr("ValueError");
                //$broadcast
                $scope.$broadcast('cellChanged', l_arg2);
                return;
            },
            //Grid Cell Change事件，因ng-gird大量資料時onBlur取用newValue有問題，建議使用onChangeGridCell
            onChangeGridCell: function ($scope, a_grid, a_row_Entity, a_col_Name, a_value) {
                //取得row
                var l_gridId = a_grid.gridId;
                var l_index = -1;
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == l_gridId) {
                        l_index = i;
                        break;
                    }
                }
                //執行[Grid Cell欄位值改變]事件 cellChanging----------------
                var l_arg2 = new Object();
                l_arg2.index = l_index;
                l_arg2.oldRow = a_row_Entity;
                l_arg2.fieldName = a_col_Name;
                l_arg2.newValue = a_value;
                l_arg2.oldValue = $scope.oldValue;
                l_arg2.scope = a_grid;
                $(l_arg2.sender).removeAttr("ValueError");
                //$broadcast
                $scope.$broadcast('cellChanging', l_arg2);
                return;
            },
            //Grid Cell onChange事件, 修正GridCell問題
            onChangeGridCell_Fix: function ($scope, a_row_Entity, a_col_Name, a_value) {
                //取得row
                a_row_Entity[a_col_Name] = a_value;
                $log.log('change=' + a_row_Entity['GOO_NO'] + '=' + a_value.toString());
            },
            //Grid Cell離開事件，同onBlur
            clearDetailSelected: function ($scope, a_index) {
                //clear selected
                $scope.gridDetails[a_index].selectAll(false);
                var l_gridId = $scope.gridDetails[a_index].ngGrid.gridId;
                unCheckGridAllSelected(l_gridId);
            },
            findGridDetail: function ($scope, a_gridId) {
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        return $scope.gridDetails[i];
                    }
                }
                return null;
            },
            findGridDetailIndex: function ($scope, a_gridId) {
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    if ($scope.gridDetails[i].gridId == a_gridId) {
                        return $scope.gridDetails[i].dataIndex;
                    }
                }
                return -i;
            },
            //--移到第一筆
            doGoFirst: function ($scope, e) {
                //警告是否存檔
                $scope.ifDirtyAndGo(e, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                    if ($scope.masterData == null) return;
                    if ($scope.masterData.length == 0) return;
                    var l_index = 0;
                    $scope.gridMaster.selectItem(l_index, true);
                    if ($scope.panelGridMaster != null) {
                        $scope.panelGridMaster.selectItem(l_index, true);
                    }
                    $scope.doEdit($scope.masterData[l_index]);
                });
            },
            //--移到上一筆
            doGoPrior: function ($scope, e) {
                //警告是否存檔
                $scope.ifDirtyAndGo(e, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                    if ($scope.masterData == null) return;
                    if ($scope.masterData.length == 0) return;
                    var l_row = $scope.editRow;
                    var l_rowId = l_row["ROWSEQ"];
                    var l_index = indexOfRowId(l_rowId, $scope.masterData);
                    l_index = l_index - 1;
                    if (l_index < 0) { l_index = 0 }
                    $scope.gridMaster.selectItem(l_index, true);
                    if ($scope.panelGridMaster != null) {
                        $scope.panelGridMaster.selectItem(l_index, true);
                    }
                    $scope.doEdit($scope.masterData[l_index]);

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                });

            },
            //--移到下一筆
            doGoNext: function ($scope, e) {
                //警告是否存檔
                $scope.ifDirtyAndGo(e, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                    if ($scope.masterData == null) return;
                    if ($scope.masterData.length == 0) return;
                    var l_row = $scope.editRow;
                    var l_rowId = l_row["ROWSEQ"];
                    var l_index = indexOfRowId(l_rowId, $scope.masterData);
                    l_index = l_index + 1;
                    if (l_index > $scope.masterData.length - 1) { l_index = $scope.masterData.length - 1 }
                    $scope.gridMaster.selectItem(l_index, true);
                    if ($scope.panelGridMaster != null) {
                        $scope.panelGridMaster.selectItem(l_index, true);
                    }
                    $scope.doEdit($scope.masterData[l_index]);

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                });
            },
            //--移到最後一筆
            doGoLast: function ($scope, e) {
                //警告是否存檔
                $scope.ifDirtyAndGo(e, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                    if ($scope.masterData == null) return;
                    if ($scope.masterData.length == 0) return;
                    var l_index = $scope.masterData.length - 1;
                    $scope.gridMaster.selectItem(l_index, true);
                    if ($scope.panelGridMaster != null) {
                        $scope.panelGridMaster.selectItem(l_index, true);
                    }
                    $scope.doEdit($scope.masterData[l_index]);

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                });
            },
            //--取消目前選取狀態(等同返回效果)
            //--MS版面專用
            doCancel: function ($scope, e) {
                //警告是否存檔
                $scope.ifDirtyAndGo(e, function () {
                    if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                    $scope.gridMaster.selectAll(false);
                    $scope.setStatus(ksiEnum.status.browse);
                    $scope.doClearDetail($scope);

                    if (!$scope.$$phase) {
                        $scope.$apply();
                    }
                });
            },
            //--批次處理doBatchOK ----批次處理 Resource.action([parameters], postData, [success], [error])
            doBatchOK: function ($scope) {
                var l_Form = $('form[name=searchForm]');
                //請輸入必填欄位！
                if (l_Form.hasClass('ng-invalid-required') && l_Form.hasClass('ng-invalid-required')) {
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    swal(msg, '', 'warning').then(function () {
                        var l_requiredObj = $scope.searchForm.$error.required[0].$name;
                        setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    }, function () { });
                    return;
                }
                //執行確定前事件 batchOKing ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;

                /*使用$q，使用異步判斷時(例如:swal的confirm)，依然會繼續執行後續存檔動作，
                               若要使用異步時須將 async 改為 true 後，就不會自動執行後續存檔動作，必須等到defer.resolve()被呼叫時才會繼續*/
                l_arg.defer = $q.defer();
                l_arg.async = false;
                l_arg.defer.promise.then(function (data) {
                    if (l_arg.cancel) {
                        if (l_arg.message)
                            swal(l_arg.message, '', 'warning').catch(swal.noop);
                        return;
                    }
                    //
                    $scope.loading = true;
                    ksiServer.batchOK({ controller: $scope.progApi }, $scope.master.searchData,
                        //success
                        function (a_data) {
                            $scope.loading = false;
                            //取得執行批次處理結果 batchOKed---------------
                            var l_arg = new Object();
                            l_arg.isShowMessage = true;
                            l_arg.message = '';
                            l_arg.oldRow = a_data;
                            $scope.$broadcast('batchOKed', l_arg);
                            if (l_arg.message == '')
                                /*作業完成！*/
                                l_arg.message = ksijsLocalized.angular.doBatchOKMsg;
                            if (l_arg.isShowMessage)
                                swal(l_arg.message, '', 'success').catch(swal.noop);
                        },
                        //error
                        function (a_err) {
                            $scope.loading = false;
                            /*作業失敗！*/
                            $scope.error = ksijsLocalized.angular.doBatchErrorMsg + '\n' + a_err.data;
                            if (typeof a_err.data != 'undefined') {
                                if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                            }
                        });
                });

                $scope.$broadcast('batchOKing', l_arg);
                if (l_arg.async == false) {
                    l_arg.defer.resolve();
                }
            },
            //--上傳檔案doUpload 
            doUpload: function ($scope) {
                //執行確定前事件 uploading ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;
                l_arg.files = [];
                $scope.$broadcast('uploading', l_arg);
                if (l_arg.cancel) {
                    if (l_arg.message)
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }
                if (l_arg.files.length == 0) {
                    /*請選擇檔案以供上傳！*/
                    swal(ksijsLocalized.angular.doUploadMsg, '', 'warning').catch(swal.noop);
                    return;
                }
                var l_fd = new FormData();
                angular.forEach(l_arg.files, function (a_fileName) {
                    l_fd.append('file', a_fileName);
                });
                //
                $scope.loading = true;
                $http.post('/api/UpLoad/UpLoadFile', l_fd,
                    {
                        transformRequest: angular.identity,
                        headers: { 'Content-Type': undefined }
                    })
                    .then(
                        function (a_data) {
                            $scope.loading = false;
                            //取得執行批次處理結果 uploaded---------------
                            var l_arg = new Object();
                            l_arg.files = a_data;
                            l_arg.isShowMessage = true;
                            l_arg.message = '';
                            $scope.$broadcast('uploaded', l_arg);
                            if (l_arg.message == '')
                                /*上傳作業完成！*/
                                l_arg.message = ksijsLocalized.angular.doUploadOKMsg;
                            if (l_arg.isShowMessage)
                                swal(l_arg.message, '', 'success').catch(swal.noop);
                        }
                        , function (a_err) {
                            $scope.loading = false;
                            /*上傳作業失敗！*/
                            $scope.error = ksijsLocalized.angular.doUploadErrorMsg + '\n' + a_err.data.ExceptionMessage;
                            if (typeof a_err.data != 'undefined') {
                                if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                            }
                        }
                    );
                return;
                // myServer.uploadFile({}, l_fd,
                // //success
                // function (a_data) {
                //     $scope.loading = false;
                //     //取得執行批次處理結果 uploaded---------------
                //     var l_arg = new Object();
                //     l_arg.files = a_data;
                //     l_arg.message = '';
                //     $scope.$broadcast('uploaded', l_arg);
                //     if (l_arg.message == '')
                //         l_arg.message = '上傳作業完成！';
                //     $window.alert(l_arg.message);
                // },
                // //error
                //  function (a_err) {
                //      $scope.loading = false;
                //      $scope.error = '上傳作業失敗! ' + '\n' + a_err.data;
                //      if (typeof a_err.data != 'undefined') {
                //          if ($scope.isShowErrorMessage) swal($scope.error,'','error');
                //      }
                //  }
                // );
            },
            doMasterUpload: function ($scope) {
                //執行確定前事件 masteruploading ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;
                l_arg.files = [];
                $scope.$broadcast('masteruploading', l_arg);
                if (l_arg.cancel) {
                    if (l_arg.message)
                        swal(l_arg.message).catch(swal.noop);
                    return;
                }
                if (l_arg.files.length == 0) {
                    /*請選擇檔案以供上傳！*/
                    swal(ksijsLocalized.angular.doUploadMsg, '', 'warning').catch(swal.noop);
                    return;
                }
                var l_fd = new FormData();
                angular.forEach(l_arg.files, function (a_fileName) {
                    l_fd.append('file', a_fileName);
                });
                //
                $scope.loading = true;
                $http.post('/api/UpLoad/UpLoadFile', l_fd,
                    {
                        transformRequest: angular.identity,
                        headers: { 'Content-Type': undefined }
                    })
                    .then(
                        function (a_data) {
                            $scope.loading = false;
                            //取得執行批次處理結果 uploaded---------------
                            var l_arg = new Object();
                            l_arg.files = a_data;
                            l_arg.isShowMessage = true;
                            l_arg.message = '';
                            $scope.$broadcast('masteruploaded', l_arg);
                            if (l_arg.message == '')
                                /*上傳作業完成！*/
                                l_arg.message = ksijsLocalized.angular.doUploadOKMsg;
                            if (l_arg.isShowMessage)
                                swal(l_arg.message, '', 'success').catch(swal.noop);
                        }
                        , function (a_err) {
                            $scope.loading = false;
                            /*上傳作業失敗！*/
                            $scope.error = ksijsLocalized.angular.doUploadErrorMsg + '\n' + a_err.data;
                            if (typeof a_err.data != 'undefined') {
                                if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                            }
                        }
                    );
                return;
                //myServer.uploadFile({}, l_fd,
                ////success
                //function (a_data) {
                //    $scope.loading = false;
                //    //取得執行批次處理結果 detailuploaded---------------
                //    var l_arg = new Object();
                //    l_arg.files = a_data;
                //    l_arg.message = '';
                //    $scope.$broadcast('masterloaded', l_arg);
                //    if (l_arg.message == '')
                //        l_arg.message = '上傳作業完成！';
                //    $window.alert(l_arg.message);
                //},
                ////error
                // function (a_err) {
                //     $scope.loading = false;
                //     $scope.error = '上傳作業失敗! ' + '\n' + a_err.data;
                //     if ($scope.isShowErrorMessage) swal($scope.error,'','error');
                // }
                //);
            },
            doImpMasterXLS: function ($scope) {
                var l_Form = $('form[name=searchForm]');
                //請輸入必填欄位！
                if (l_Form.hasClass('ng-invalid-required') && l_Form.hasClass('ng-invalid-required')) {
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    swal(msg, '', 'warning').then(function () {
                        var l_requiredObj = $scope.searchForm.$error.required[0].$name;
                        setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    }, function () { });
                    return;
                }

                //執行確定前事件 impMasterXLSing ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;
                $scope.$broadcast('impMasterXLSing', l_arg);
                if (l_arg.cancel) {
                    if (l_arg.message)
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }



                $scope.loading = true;
                ksiServer.impMasterXLS({ controller: $scope.progApi }, $scope.master.searchData,
                    //success
                    function (a_data) {
                        $scope.loading = false;
                        //----
                        //angular.copy($scope.detailsData, $scope.detailsData_old);
                        //$scope.detailsData[a_index] = [];
                        //$scope.curRowId_D[a_index] = 0;
                        //for (var i = 0; i < a_data.ROWS.length; i++) {
                        //    $scope.detailsData[a_index].push(a_data.ROWS[i.toString()]);

                        //}
                        //----
                        //取得執行批次處理結果 impMasterXLSed---------------
                        var l_arg = new Object();
                        l_arg.isShowMessage = true;
                        l_arg.message = '';
                        l_arg.result = a_data;
                        $scope.$broadcast('impMasterXLSed', l_arg);
                        if (l_arg.message == '')
                            /*作業完成！*/
                            l_arg.message = ksijsLocalized.angular.doBatchOKMsg;
                        if (l_arg.isShowMessage)
                            swal(l_arg.message, '', 'success').catch(swal.noop);
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        $scope.error = ksijsLocalized.angular.doBatchErrorMsg + '\n' + a_err.data;

                        /*作業失敗！*/
                        var l_arg = new Object();
                        l_arg.error = a_err;
                        l_arg.msg = $scope.error;
                        l_arg.isShowMessage = true;
                        $scope.$broadcast('impMasterXLS_error', l_arg);

                        if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);
                    }
                );
            },
            //--上傳檔案doDetailUpload 
            doDetailUpload: function ($scope, a_index) {
                //執行確定前事件 detailuploading ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;
                l_arg.files = [];
                l_arg.index = a_index;
                $scope.$broadcast('detailuploading', l_arg);
                if (l_arg.cancel) {
                    if (l_arg.message)
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }
                if (l_arg.files.length == 0) {
                    /*請選擇檔案以供上傳！*/
                    swal(ksijsLocalized.angular.doUploadMsg, '', 'warning').catch(swal.noop);
                    return;
                }
                var l_fd = new FormData();
                angular.forEach(l_arg.files, function (a_fileName) {
                    l_fd.append('file', a_fileName);
                });
                //
                $scope.loading = true;
                $http.post('/api/UpLoad/UpLoadFile', l_fd,
                    {
                        transformRequest: angular.identity,
                        headers: { 'Content-Type': undefined }
                    })
                    .then(
                        function (a_data) {
                            $scope.loading = false;
                            //取得執行批次處理結果 uploaded---------------
                            var l_arg = new Object();
                            l_arg.files = a_data;
                            l_arg.isShowMessage = true;
                            l_arg.message = '';
                            l_arg.index = a_index;
                            $scope.$broadcast('detailuploaded', l_arg);
                            if (l_arg.message == '')
                                /*上傳作業完成！*/
                                l_arg.message = ksijsLocalized.angular.doUploadOKMsg;
                            if (l_arg.isShowMessage)
                                swal(l_arg.message, '', 'success').catch(swal.noop);
                        }
                        ,function (a_err) {
                            $scope.loading = false;
                            /*上傳作業失敗！*/
                            $scope.error = ksijsLocalized.angular.doUploadErrorMsg + '\n' + a_err.data.ExceptionMessage;
                            if (typeof a_err.data != 'undefined') {
                                if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                            }
                        }
                    );
                return;
                //myServer.uploadFile({}, l_fd,
                ////success
                //function (a_data) {
                //    $scope.loading = false;
                //    //取得執行批次處理結果 detailuploaded---------------
                //    var l_arg = new Object();
                //    l_arg.files = a_data;
                //    l_arg.message = '';
                //    l_arg.index = a_index;
                //    $scope.$broadcast('detailuploaded', l_arg);
                //    if (l_arg.message == '')
                //        l_arg.message = '上傳作業完成！';
                //    $window.alert(l_arg.message);
                //},
                ////error
                // function (a_err) {
                //     $scope.loading = false;
                //     $scope.error = '上傳作業失敗! ' + '\n' + a_err.data;
                //     if($scope.isShowErrorMessage) swal($scope.error,'','error');
                // }
                //);
            },
            doImpDetailXLS: function ($scope, a_index) {
                var l_Form = $('form[name=searchForm]');
                //請輸入必填欄位！
                if (l_Form.hasClass('ng-invalid-required') && l_Form.hasClass('ng-invalid-required')) {
                    var msg = ksijsLocalized.angular.requiredFieldMsg;/*請輸入紅色必填欄位！*/
                    swal(msg, '', 'warning').then(function () {
                        var l_requiredObj = $scope.searchForm.$error.required[0].$name;
                        setTimeout(function () { setFocusByName(l_requiredObj); }, 10);
                    }, function () { });
                    return;
                }

                ////產生異動資料 delta ---------------
                //var l_delta = newDeltaMD();
                ////單檔
                //$scope.masterDelta.oldRow = null;
                //$scope.masterDelta.newRow = $scope.editRow;
                //l_delta.masterRow = $scope.masterDelta;
                ////明細檔
                //if ($scope.details.length > 0) {
                //    for (var i = 0; i < $scope.details.length; i++) {
                //        var l_deltaDetail = new newDeltaDetail();
                //        l_deltaDetail.id = i.toString();
                //        for (var j = 0; j < $scope.detailsData[i].length; j++) {
                //            var l_deltaRow = newDeltaRow();
                //            l_deltaRow.newRow = $scope.detailsData[i][j];
                //            l_deltaDetail.rows.push(l_deltaRow);
                //        }
                //        l_delta.details.push(l_deltaDetail);
                //    }
                //}


                //執行確定前事件 impDetailXLSing ---------------
                var l_arg = new Object();
                l_arg.message = '';
                l_arg.cancel = false;
                l_arg.index = a_index;
                $scope.$broadcast('impDetailXLSing', l_arg);
                if (l_arg.cancel) {
                    if (l_arg.message)
                        swal(l_arg.message, '', 'warning').catch(swal.noop);
                    return;
                }



                $scope.loading = true;
                ksiServer.impDetailXLS({ controller: $scope.progApi }, $scope.master.searchData,
                    //success
                    function (a_data) {
                        $scope.loading = false;
                        //----
                        $scope.curRowId_D[a_index] = 0;
                        for (var i = 0; i < a_data.ROWS.length; i++) {
                            $scope.detailsData[a_index].push(a_data.ROWS[i.toString()]);
                        }
                        //----
                        //取得執行批次處理結果 impDetailXLSed---------------
                        var l_arg = new Object();
                        l_arg.isShowMessage = true;
                        l_arg.message = '';
                        l_arg.result = a_data;
                        l_arg.index = a_index;
                        $scope.$broadcast('impDetailXLSed', l_arg);
                        if (l_arg.message == '')
                            /*作業完成！*/
                            l_arg.message = ksijsLocalized.angular.doBatchOKMsg
                        if (l_arg.isShowMessage)
                            swal(l_arg.message, '', 'success').catch(swal.noop);
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        $scope.error = ksijsLocalized.angular.doBatchErrorMsg + '\n' + a_err.data;

                        /*作業失敗！*/
                        var l_arg = new Object();
                        l_arg.error = a_err;
                        l_arg.msg = $scope.error;
                        l_arg.isShowMessage = true;
                        $scope.$broadcast('impMasterXLS_error', l_arg);

                        if ($scope.isShowErrorMessage && l_arg.isShowMessage) swal(l_arg.msg, '', 'error').catch(swal.noop);
                    }
                );
            },
            //匯出明細Excel檔案
            doExpDetailTemplate: function ($scope, a_index) {
                var l_arg = new Object();
                $scope.$broadcast('expDetailTemplateing', l_arg);
                $scope.loading = true;
                ksiServer.expDetailTemplate({ controller: $scope.progApi, a_index: a_index }, a_index,
                    //success
                    function (a_data) {
                        $scope.loading = false;
                        //執行[匯出明細Excel檔案]後事件 expXLS_Ded ---------------
                        var l_arg = new Object();
                        l_arg.fileName = a_data.FileName;
                        l_arg.saveName = a_data.SaveName;
                        $scope.$broadcast('expDetailTemplateed', l_arg);
                        location.href = '/api/apiSys/getFile?FileName=' + l_arg.fileName + "&SaveName=" + l_arg.saveName;
                    },
                    //error
                    function (a_err) {
                        $scope.loading = false;
                        /*匯出明細Excel檔案時發生錯誤！*/
                        $scope.error = ksijsLocalized.angular.doExpDetailTemplateMsg  + '\n' + a_err.data;
                        if (typeof a_err.data != 'undefined') {
                            if ($scope.isShowErrorMessage) swal($scope.error, '', 'error').catch(swal.noop);
                        }
                    }
                );
            },
            //子查詢關閉
            doCloseModal: function ($scope, $event) {
                //子查詢關閉，將form設定為未修改狀態
                if (!isNull($scope.masterForm)) { $scope.masterForm.$setPristine(); }
                var l_arg = new Object();
                l_arg.sender = $scope.progNo.toUpperCase();
                //將結果回傳給主視窗
                $scope.mScope.$broadcast("quModalClosed", l_arg);
                if (!$scope.mScope.$$phase) {
                    $scope.mScope.$apply();
                }
                hideQuModal();
                $event.stopPropagation();//防止執行row click
            },

            //多國語系
            i18n: function ($scope, a_obj, a_TW_NA) {
                if (typeof $scope.dicDATA == 'undefined') {
                    return a_TW_NA;
                }
                else {
                    if ($scope.dicDATA.length > 0) {
                        var n_COL_NA = ""; var l_find = false;
                        for (var i = 0; i < $scope.dicDATA.length; i++) {
                            if ($scope.dicDATA[i].OBJ_ID.toUpperCase() == a_obj.toUpperCase()) {
                                n_COL_NA = $scope.dicDATA[i].COL_NA;
                                l_find = true;
                                break;
                            }
                        }
                        if (!l_find) {
                            n_COL_NA = a_TW_NA;
                            //避免讀取太慢，改為非同步
                            $timeout(function () {
                                var l_delta = newDeltaQuOther();
                                l_delta.name = "DICM3";     //指定那一個查詢
                                l_delta.oldRow.OBJ_ID = a_obj; //查詢參數OBJ_ID的值
                                l_delta.oldRow.PROG_NO = $scope.progNo; //查詢參數PROG_NO的值
                                l_delta.oldRow.PROG_ID = nvl($window._Prog_Id, '0'); //查詢參數PROG_ID的值
                                l_delta.oldRow.TW_NA = a_TW_NA;
                                var l_dr = findRow($scope.dicTemp, 'KEY', a_obj);
                                if (l_dr == null) {
                                    var l_obj = new Object();
                                    l_obj['KEY'] = a_obj;
                                    l_obj['VALUE'] = a_obj;
                                    $scope.dicTemp.push(l_obj);
                                    $scope.doQuOtherByUrl('apiIndex', l_delta).then(function (a_result) {
                                        // success
                                        var l_DICM3 = a_result.DICM3;
                                        //$scope.cache[i] = (l_DICM3[0]["COL_NA"]);
                                        var l_dr2 = findRow($scope.dicTemp, 'KEY', a_obj);
                                        l_dr2['VALUE'] = l_DICM3[0]["COL_NA"];
                                        return l_DICM3[0]["COL_NA"];
                                    });
                                }
                                else {
                                    //var i = $scope.Dic.indexOf(a_obj);
                                    //return $scope.cache[i];
                                    //var l_dr = findRow($scope.dicTemp, 'KEY', a_obj);
                                    return l_dr['VALUE'];
                                }
                            }, 100);
                        }
                        return n_COL_NA;
                    }
                    //insert into mkfdicm3
                    else {
                        if (isEmpty(a_obj)) {
                            return a_TW_NA;
                        }
                        else {
                            var l_delta = newDeltaQuOther();
                            l_delta.name = "DICM3";     //指定那一個查詢
                            l_delta.oldRow.OBJ_ID = a_obj; //查詢參數OBJ_ID的值
                            l_delta.oldRow.PROG_NO = $scope.progNo; //查詢參數PROG_NO的值
                            l_delta.oldRow.PROG_ID = nvl($window._Prog_Id, '0'); //查詢參數PROG_ID的值
                            l_delta.oldRow.TW_NA = a_TW_NA;
                            var l_dr = findRow($scope.dicTemp, 'KEY', a_obj);
                            if (l_dr == null) {
                                var l_obj = new Object();
                                l_obj['KEY'] = a_obj;
                                l_obj['VALUE'] = a_obj;
                                $scope.dicTemp.push(l_obj);
                                $scope.doQuOtherByUrl('apiIndex', l_delta).then(function (a_result) {
                                    // success
                                    var l_DICM3 = a_result.DICM3;
                                    //$scope.cache[i] = (l_DICM3[0]["COL_NA"]);
                                    var l_dr2 = findRow($scope.dicTemp, 'KEY', a_obj);
                                    l_dr2['VALUE'] = l_DICM3[0]["COL_NA"];
                                    return l_DICM3[0]["COL_NA"];
                                });
                            }
                            else {
                                //var i = $scope.Dic.indexOf(a_obj);
                                //return $scope.cache[i];
                                //var l_dr = findRow($scope.dicTemp, 'KEY', a_obj);
                                return l_dr['VALUE'];
                            }
                        }
                    }
                }
            },
            //重置Grid Column Header(多語系)
            setI18nGrid_One: function ($scope, a_grid, a_lang, a_alias) {
                var l_lang_grid = a_lang.toLowerCase();
                a_grid.i18n = l_lang_grid;
                if (a_grid.$gridScope != null) {
                    var l_columns = a_grid.$gridScope.columns;
                    angular.forEach(l_columns, function (a_col) {
                        //a_col.displayName = a_col.displayName + 'a';
                        var l_col_na = $scope.i18n(a_alias + nvl(a_col.field, a_col.displayName), a_col.displayName);
                        a_col.displayName = nvl(l_col_na, a_col.displayName);
                    })
                }
            },
            //重置Grid Column Header(多語系)
            setI18nGrid: function ($scope, a_lang) {
                this.setI18nGrid_One($scope, $scope.gridMaster, a_lang, 'gm');
                //detail
                for (var i = 0; i < $scope.gridDetails.length; i++) {
                    this.setI18nGrid_One($scope, $scope.gridDetails[i], a_lang, 'g' + parseInt(i));
                }
                return;
                // if ($scope.gridMaster.$gridScope != null) {
                //     var l_columns = $scope.gridMaster.$gridScope.columns;
                //     angular.forEach(l_columns, function (a_col) {
                //         //a_col.displayName = a_col.displayName + 'a';
                //         var l_col_na = $scope.i18n('gm' + a_col.field, a_lang, a_col.displayName);
                //         a_col.displayName = nvl(l_col_na, a_col.displayName);
                //     })
                // }
            },
            //開啟說明視窗
            openManualModal: function ($scope) {
                var myModal = new bootstrap.Modal(document.getElementById('manualModal'));
                myModal.show();
                //$("#manualModal").modal({
                //    backdrop: true,
                //    keyboard: true,
                //});
            }
        } //-- end return
    }])

    .filter('propsFilter', function () {
        return function (items, props) {
            var out = [];

            if (angular.isArray(items)) {
                var keys = Object.keys(props);

                items.forEach(function (item) {
                    var itemMatches = false;

                    for (var i = 0; i < keys.length; i++) {
                        var prop = keys[i];
                        var text = props[prop].toLowerCase();
                        var target = item[prop];
                        if (!target) {
                            target = "";
                        }
                        if (target.toString().toLowerCase().indexOf(text) !== -1) {
                            itemMatches = true;
                            break;
                        }
                    }

                    if (itemMatches) {
                        out.push(item);
                    }
                });
            } else {
                // Let the output be the input untouched
                out = items;
            }

            return out;
        };
    })

    //金額格式並不顯示小數0 if 123.40 => 123.4 , 123.00 => 123
    .filter('decimalMoney', ['$filter', function ($filter) {
        return function (str) {
            var countDecimals = 0;
            if (!isNaN(str)) countDecimals = Number(str).countDecimals();
            return $filter('number')(str, countDecimals);
        }
    }]);//--end
