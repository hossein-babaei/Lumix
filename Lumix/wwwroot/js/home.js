new Swiper('#main-slider', {
    spaceBetween: 0,
    effect: 'fade',
    preloadImages: false,
    grabCursor: true,
    loop: true,
    autoplay: {
        delay: 5000,
        disableOnInteraction: true,
    },
    pagination: {
        el: '#main-slider .swiper-pagination',
        clickable: true
    },
    navigation: {
        nextEl: '#main-slider .hb-swiper-prev',
        prevEl: '#main-slider .hb-swiper-next',
    }
});

var Berakpoints1 = {
    1200: {
        slidesPerGroup: 1,
        slidesPerView: 4,
        spaceBetween: 30,
    },
    960: {
        slidesPerGroup: 1,
        slidesPerView: 3,
        spaceBetween: 30,
    },
    450: {
        speed: 300,
        slidesPerGroup: 1,
        slidesPerView: 2,
        spaceBetween: 30,
    },
    320: {
        speed: 300,
        slidesPerGroup: 1,
        slidesPerView: 1,
        spaceBetween: 30,
    }
}

new Swiper('#popular-slider .swiper-container', {
    speed: 800,
    lazy: true,
    loop: true,
    centeredSlides: false,
    grabCursor: true,
    breakpoints: Berakpoints1,
    navigation: {
        nextEl: '#popular-slider .hb-swiper-prev',
        prevEl: '#popular-slider .hb-swiper-next',
    }
});

var Berakpoints2 = {
    1200: {
        slidesPerGroup: 1,
        slidesPerView: 3,
        spaceBetween: 30,
    },
    960: {
        slidesPerGroup: 1,
        slidesPerView: 2,
        spaceBetween: 30,
    },
    600: {
        slidesPerGroup: 1,
        slidesPerView: 2,
        spaceBetween: 15,
    },
    320: {
        speed: 300,
        slidesPerGroup: 1,
        slidesPerView: 1,
        spaceBetween: 30,
    },
}

new Swiper('#home-blog .swiper-container', {
    speed: 800,
    lazy: true,
    loop: true,
    centeredSlides: false,
    grabCursor: true,
    breakpoints: Berakpoints2,
    navigation: {
        nextEl: '#home-blog .hb-swiper-prev',
        prevEl: '#home-blog .hb-swiper-next',
    }
});

new Swiper('#feedback-slider', {
    spaceBetween: 30,
    lazy: true,
    loop: true,
    pagination: {
        el: '#feedback-slider .swiper-pagination',
        clickable: true
    },
    navigation: {
        nextEl: '#feedback-slider .hb-swiper-prev',
        prevEl: '#feedback-slider .hb-swiper-next',
    }
});

$('#home-blog .details p').each(function (i, e) {
    $clamp(e, { clamp: 4 });
});