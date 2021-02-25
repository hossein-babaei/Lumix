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
    loop: false,
    centeredSlides: false,
    grabCursor: true,
    breakpoints: Berakpoints1,
    navigation: {
        nextEl: '#main-slider .hb-swiper-prev',
        prevEl: '#main-slider .hb-swiper-next',
    }
});