$(function () {
  var CATEGORY_LABELS = {
    savory: "Savory",
    sweet: "Sweet",
    drinks: "Drinks"
  };

  var activeCategory = "all";
  var lastSurpriseId = null;
  var listRequestSeq = 0;
  var surpriseRequestSeq = 0;
  var isLoadingList = false;

  var $grid = $("#snack-grid");
  var $filterButtons = $(".filter-btn");
  var $surpriseBtn = $("#surprise-btn");
  var $clearSurpriseBtn = $("#clear-surprise-btn");
  var $statusBanner = $("#status-banner");
  var $statusMessage = $("#status-message");
  var $retryBtn = $("#retry-btn");
  var $announcer = $("#sr-announcer");

  function hideError() {
    $statusBanner.prop("hidden", true);
  }

  function showError(message) {
    $statusMessage.text(message);
    $statusBanner.prop("hidden", false);
  }

  function updateCounts(counts) {
    if (!counts) {
      return;
    }

    $('[data-count-for="all"]').text(counts.all);
    $('[data-count-for="savory"]').text(counts.savory);
    $('[data-count-for="sweet"]').text(counts.sweet);
    $('[data-count-for="drinks"]').text(counts.drinks);
  }

  function clearSurpriseHighlight() {
    $grid.removeClass("has-surprise");
    $grid
      .find(".snack-card.is-surprised")
      .removeClass("is-surprised")
      .removeAttr("title");
    $clearSurpriseBtn.prop("hidden", true);
  }

  function releaseSurprise() {
    if (!$grid.hasClass("has-surprise")) {
      return;
    }

    clearSurpriseHighlight();
    lastSurpriseId = null;
    $announcer.text("Surprise highlight cleared.");
  }

  function renderSnacks(items) {
    clearSurpriseHighlight();
    $grid.empty();

    $.each(items, function (_index, snack) {
      var categoryLabel = CATEGORY_LABELS[snack.category] || snack.category;

      var $card = $("<article>", {
        class: "snack-card",
        "data-snack-id": snack.id,
        role: "listitem"
      });

      var $media = $("<div>", { class: "snack-media" });
      var $img = $("<img>", {
        src: snack.imageUrl,
        alt: snack.name + " illustration",
        loading: "lazy"
      });
      var $badge = $("<span>", { class: "surprise-badge" }).text("Surprise Pick!");
      $media.append($img, $badge);

      var $body = $("<div>", { class: "snack-body" });
      var $pill = $("<span>", {
        class: "category-pill category-pill--" + snack.category
      }).text(categoryLabel);
      var $title = $("<h2>", { class: "snack-title" }).text(snack.name);
      var $tagline = $("<p>", { class: "snack-tagline" }).text(snack.tagline);

      $body.append($pill, $title, $tagline);
      $card.append($media, $body);
      $grid.append($card);
    });
  }

  function setActiveButton(category) {
    $filterButtons.each(function () {
      var $btn = $(this);
      var isSelected = $btn.data("category") === category;
      $btn.toggleClass("is-active", isSelected);
      $btn.attr("aria-pressed", isSelected ? "true" : "false");
    });
  }

  function loadSnacks(category) {
    var seq = ++listRequestSeq;
    ++surpriseRequestSeq;
    isLoadingList = true;
    activeCategory = category;
    lastSurpriseId = null;
    setActiveButton(category);
    clearSurpriseHighlight();
    hideError();
    $surpriseBtn.prop("disabled", true);

    $.get("/api/snacks", { category: category })
      .done(function (response) {
        if (seq !== listRequestSeq) {
          return;
        }
        updateCounts(response.counts);
        renderSnacks(response.items || []);
      })
      .fail(function () {
        if (seq !== listRequestSeq) {
          return;
        }
        showError("Could not load snacks right now. Please try again.");
      })
      .always(function () {
        if (seq !== listRequestSeq) {
          return;
        }
        isLoadingList = false;
        $surpriseBtn.prop("disabled", false);
      });
  }

  function triggerSurprise() {
    if (isLoadingList) {
      return;
    }

    var seq = ++surpriseRequestSeq;
    var requestedCategory = activeCategory;
    var params = { category: requestedCategory };
    if (lastSurpriseId) {
      params.excludeId = lastSurpriseId;
    }

    hideError();
    $surpriseBtn.prop("disabled", true);

    $.get("/api/snacks/surprise", params)
      .done(function (response) {
        if (seq !== surpriseRequestSeq || !response || !response.snack) {
          return;
        }
        if (response.activeCategory !== activeCategory) {
          return;
        }

        clearSurpriseHighlight();
        var $target = $grid.find('.snack-card[data-snack-id="' + response.snack.id + '"]');
        if ($target.length === 0) {
          return;
        }

        $grid.addClass("has-surprise");
        $target
          .addClass("is-surprised")
          .attr("title", "Click to clear highlight");
        $clearSurpriseBtn.prop("hidden", false);
        lastSurpriseId = response.snack.id;
        $announcer.text("Surprise pick: " + response.snack.name);

        if (typeof $target[0].scrollIntoView === "function") {
          $target[0].scrollIntoView({ behavior: "smooth", block: "center" });
        }
      })
      .fail(function () {
        if (seq !== surpriseRequestSeq) {
          return;
        }
        showError("Could not pick a surprise snack right now. Please try again.");
      })
      .always(function () {
        if (!isLoadingList && seq === surpriseRequestSeq) {
          $surpriseBtn.prop("disabled", false);
        }
      });
  }

  $filterButtons.on("click", function () {
    var selectedCategory = $(this).data("category");
    if (!selectedCategory) {
      return;
    }
    loadSnacks(selectedCategory);
  });

  $surpriseBtn.on("click", triggerSurprise);
  $clearSurpriseBtn.on("click", releaseSurprise);
  $grid.on("click", ".snack-card.is-surprised", releaseSurprise);
  $(document).on("keydown", function (event) {
    if (event.key === "Escape") {
      releaseSurprise();
    }
  });
  $retryBtn.on("click", function () {
    loadSnacks(activeCategory);
  });

  loadSnacks("all");
});
