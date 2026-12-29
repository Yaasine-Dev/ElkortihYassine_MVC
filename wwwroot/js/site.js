const menuToggle = document.querySelector('#menu-toggle');
const primaryNavigation = document.querySelector('#primary-navigation');

const setNavigationExpanded = (expanded) => {
    menuToggle?.setAttribute('aria-expanded', String(expanded));
    menuToggle?.setAttribute('aria-label', expanded ? 'Fermer le menu' : 'Ouvrir le menu');
    primaryNavigation?.classList.toggle('hidden', !expanded);
};

menuToggle?.addEventListener('click', () => {
    const isExpanded = menuToggle.getAttribute('aria-expanded') === 'true';
    setNavigationExpanded(!isExpanded);
});

primaryNavigation?.addEventListener('click', (event) => {
    if (event.target instanceof Element && event.target.closest('a, button') && window.matchMedia('(max-width: 1279px)').matches) {
        setNavigationExpanded(false);
    }
});

document.addEventListener('keydown', (event) => {
    if (event.key === 'Escape' && menuToggle?.getAttribute('aria-expanded') === 'true') {
        setNavigationExpanded(false);
        menuToggle.focus();
    }
});

const walk = document.querySelector('#learning-walk');
if (walk) {
    const runner = document.querySelector('#walk-runner');
    const progress = document.querySelector('#walk-progress');
    const journey = document.querySelector('#home-journey');
    const stopTitle = document.querySelector('#walk-stop-title');
    const stopDescription = document.querySelector('#walk-stop-description');
    const stops = journey ? Array.from(journey.querySelectorAll('[data-walk-stop]')) : [];
    const stopLinks = Array.from(document.querySelectorAll('[data-walk-link]'));
    const hideButton = document.querySelector('#walk-hide');
    const showButton = document.querySelector('#walk-show');
    const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)');
    let activeStop = -1;
    let animationFrame = 0;
    let runningTimer;

    const updateWalk = () => {
        animationFrame = 0;
        const journeyTop = journey ? journey.getBoundingClientRect().top + window.scrollY : 0;
        const journeyScroll = journey ? Math.max(1, journey.offsetHeight - window.innerHeight) : 1;
        const scrollProgress = Math.min(1, Math.max(0, (window.scrollY - journeyTop) / journeyScroll));
        const position = 4 + scrollProgress * 92;
        runner?.style.setProperty('--walk-position', `${position}%`);
        progress?.style.setProperty('--walk-progress', `${scrollProgress * 100}%`);

        const readingLine = window.scrollY + window.innerHeight * 0.43;
        let nextStop = 0;
        stops.forEach((stop, index) => {
            if (stop.getBoundingClientRect().top + window.scrollY <= readingLine) {
                nextStop = index;
            }
        });

        if (nextStop !== activeStop) {
            activeStop = nextStop;
            const stop = stops[activeStop];
            if (stopTitle) stopTitle.textContent = stop.dataset.walkTitle || '';
            if (stopDescription) stopDescription.textContent = stop.dataset.walkDescription || '';
            stopLinks.forEach((link, index) => {
                if (index === activeStop) {
                    link.setAttribute('aria-current', 'step');
                } else {
                    link.removeAttribute('aria-current');
                }
            });
        }
    };

    const scheduleWalkUpdate = () => {
        if (!animationFrame) animationFrame = window.requestAnimationFrame(updateWalk);
    };

    window.addEventListener('scroll', () => {
        runner?.classList.add('is-running');
        window.clearTimeout(runningTimer);
        runningTimer = window.setTimeout(() => runner?.classList.remove('is-running'), 180);
        scheduleWalkUpdate();
    }, { passive: true });
    window.addEventListener('resize', scheduleWalkUpdate, { passive: true });
    window.addEventListener('load', scheduleWalkUpdate, { once: true });

    stopLinks.forEach((link) => {
        link.addEventListener('click', () => {
            runner?.classList.add('is-running');
            window.setTimeout(() => runner?.classList.remove('is-running'), 180);
        });
    });

    hideButton?.addEventListener('click', () => {
        walk.hidden = true;
        showButton?.removeAttribute('hidden');
        showButton?.focus();
    });
    showButton?.addEventListener('click', () => {
        walk.hidden = false;
        showButton?.setAttribute('hidden', '');
        hideButton?.focus();
        scheduleWalkUpdate();
    });

    if (reducedMotion.matches) runner?.classList.remove('is-running');
    reducedMotion.addEventListener('change', (event) => {
        if (event.matches) runner?.classList.remove('is-running');
    });
    scheduleWalkUpdate();
}

const quizForm = document.querySelector('[data-quiz-game]');
if (quizForm) {
    const questions = Array.from(quizForm.querySelectorAll('[data-quiz-question]'));
    const previousButton = document.querySelector('#quiz-previous');
    const nextButton = document.querySelector('#quiz-next');
    const submitButton = document.querySelector('#quiz-submit');
    const stepLabel = document.querySelector('#quiz-step-label');
    const answeredCount = document.querySelector('#quiz-answered-count');
    const progressContainer = document.querySelector('#quiz-game-progress');
    const progressBar = document.querySelector('#quiz-progress-bar');
    const progressTrack = progressBar?.parentElement;
    const message = document.querySelector('#quiz-game-message');
    let currentQuestion = 0;

    const updateAnsweredStatus = () => {
        const answered = questions.filter((question) => question.querySelector('input[type="radio"]:checked, input[type="checkbox"]:checked')).length;
        if (answeredCount) answeredCount.textContent = `${answered} / ${questions.length} répondues`;
    };

    const showQuestion = (index, focus = true) => {
        currentQuestion = Math.min(Math.max(index, 0), questions.length - 1);
        questions.forEach((question, questionIndex) => {
            question.hidden = questionIndex !== currentQuestion;
        });
        if (stepLabel) stepLabel.textContent = `Question ${currentQuestion + 1} sur ${questions.length}`;
        if (progressBar) progressBar.style.width = `${((currentQuestion + 1) / questions.length) * 100}%`;
        if (progressTrack) progressTrack.setAttribute('aria-valuenow', String(currentQuestion + 1));
        if (previousButton) previousButton.disabled = currentQuestion === 0;
        if (previousButton) previousButton.hidden = false;
        if (nextButton) nextButton.hidden = currentQuestion === questions.length - 1;
        if (submitButton) submitButton.hidden = currentQuestion !== questions.length - 1;
        if (focus) questions[currentQuestion].querySelector('legend')?.focus?.();
    };

    if (questions.length > 0) {
        quizForm.classList.add('quiz-game--enhanced');
        progressContainer?.removeAttribute('hidden');
        previousButton?.removeAttribute('hidden');
        nextButton?.removeAttribute('hidden');
        showQuestion(0, false);
        updateAnsweredStatus();

        previousButton?.addEventListener('click', () => showQuestion(currentQuestion - 1));
        nextButton?.addEventListener('click', () => showQuestion(currentQuestion + 1));
        quizForm.addEventListener('change', updateAnsweredStatus);
        quizForm.addEventListener('submit', (event) => {
            const unansweredCount = questions.filter((question) => !question.querySelector('input[type="radio"]:checked, input[type="checkbox"]:checked')).length;
            if (unansweredCount > 0 && !window.confirm(`Il reste ${unansweredCount} question(s) sans réponse. Soumettre quand même ?`)) {
                event.preventDefault();
                if (message) message.textContent = 'Tu peux revenir aux questions sans réponse avant de terminer.';
                const firstUnanswered = questions.findIndex((question) => !question.querySelector('input[type="radio"]:checked, input[type="checkbox"]:checked'));
                showQuestion(firstUnanswered);
            }
        });
    }
}
