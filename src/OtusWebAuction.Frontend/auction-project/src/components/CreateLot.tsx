import {type ChangeEvent, type SubmitEvent, useEffect, useState} from "react";
import Form from "react-bootstrap/Form";
import Button from "react-bootstrap/esm/Button";
import {apiFetch, readErrorMessage} from "../api.ts";
import DatePicker from "react-datepicker";
import "react-datepicker/dist/react-datepicker.css";
import {ValidateLotImages, ValidateLotRequest, decimalRegex} from "./validation.ts"
import {type LotProps, type CategoryDto, type ValidateResult, type LotDto} from "../interfaces/LotInterface.ts"
import {useNavigate} from "react-router";

function CreateLot(){
    const  [request, setRequest] = useState<LotProps>({
        name: '',
        description: '',
        category: '',
        categoryId: null,
        startPrice: 0,
        buyoutPrice: 0,
        minStep: 0,
        endAt: null
    });
    const [categories, setCategories] = useState<CategoryDto[]>([]);
    const [categoriesError, setCategoriesError] = useState<string | null>(null);
    const [errors, setErrors] = useState<ValidateResult | null>(null);
    const [submitError, setSubmitError] = useState<string | null>(null);
    const [cover, setCover] = useState<File | null>(null);
    const [images, setImages] = useState<File[]>([]);
    const navigate = useNavigate();

    useEffect(() => {
        async function loadCategories() {
            try {
                const response = await apiFetch('/Category/GetAllPerentCategory');
                if (!response.ok) {
                    setCategoriesError('Не удалось загрузить категории');
                    return;
                }
                const data: CategoryDto[] = await response.json();
                setCategories(data);
            } catch {
                setCategoriesError('Сервер недоступен');
            }
        }

        void loadCategories();
    }, []);

    async function handleSubmit(event: SubmitEvent<HTMLFormElement>): Promise<void> {
        event.preventDefault();

        const submitter = event.submitter;
        const name = submitter instanceof HTMLButtonElement ? submitter.name : '';

        if (name === 'draft') {
            const imageValidation = ValidateLotImages(cover, images, false);
            setErrors(imageValidation === null ? null : emptyLotErrors(imageValidation));
            if (imageValidation !== null) {
                return;
            }

            try {
                setSubmitError(null);
                const response = await apiFetch('/Lot/CreateLot', {
                    method: 'POST',
                    body: cover === null && images.length === 0
                        ? JSON.stringify(request)
                        : buildLotForm(request, cover, images),
                });
                if (!response.ok) {
                    setSubmitError(await readErrorMessage(response, 'Не удалось сохранить лот'));
                    return;
                }

                const lot: LotDto = await response.json();
                navigate(`/Lot/${lot.id}`, { state: lot });
            } catch {
                setSubmitError('Сервер недоступен');
            }
        } else if (name === 'publish') {
            const validation = ValidateLotRequest(request);
            const imageValidation = ValidateLotImages(cover, images, true);
            const nextErrors = mergeErrors(validation, imageValidation);
            setErrors(nextErrors);
            if (nextErrors !== null) {
                return;
            }

            try {
                setSubmitError(null);
                const response = await apiFetch('/Lot/CreateLot', {
                    method: 'POST',
                    body: buildLotForm(request, cover, images),
                });
                if (!response.ok) {
                    setSubmitError(await readErrorMessage(response, 'Не удалось сохранить лот'));
                    return;
                }

                const lot: LotDto = await response.json();
                navigate(`/Lot/${lot.id}`, { state: lot });
            } catch {
                setSubmitError('Сервер недоступен');
            }
        }
    }

    function handleCoverChange(event: ChangeEvent<HTMLInputElement>) {
        setCover(event.target.files?.[0] ?? null);
    }

    function handleImagesChange(event: ChangeEvent<HTMLInputElement>) {
        setImages(event.target.files === null ? [] : Array.from(event.target.files));
    }

    function handleChange(event: ChangeEvent<HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement>) {
        const name = event.target.name;
        let value = event.target.value;

        if (name === 'startPrice' || name === 'buyoutPrice' || name === 'minStep') {
            const char = value[value.length - 1];
            if (char && !isValidChar(char)) {
                value = value.slice(0, -1);
            }
        }

        if (name === 'categoryId') {
            const selected = categories.find(category => String(category.id) === value);
            setRequest(prev => ({
                ...prev,
                categoryId: value === '' ? null : value,
                category: selected?.name ?? '',
            }));
            return;
        }
        else if (name === 'endAt') {
            setRequest(prev => ({
                ...prev,
                endAt: value === '' ? null : new Date(value),
            }));
            return;
        }
        else if (name === 'startPrice')
        {
            setRequest(prev => ({
                ...prev,
                [name]: value === '' ? null : Number(value),
            }));
            setRequest(prev => ({
                ...prev,
                ['buyoutPrice']: value === '' ? null : Number(value),
            }));
            return;
        }
        else if (name === 'buyoutPrice' || name === 'minStep') {
            setRequest(prev => ({
                ...prev,
                [name]: value === '' ? null : Number(value),
            }));
            return;
        }
        else {
            setRequest(prev => ({ ...prev, [name]: value }));
        }
    }

    function isValidChar(char: string): boolean {
        return decimalRegex.test(char);
    }

    return (
        <>
            <h1>Create Lot</h1>
            <Form noValidate onSubmit={handleSubmit}>
                <Form.Group className="mb-3" controlId="form-name">
                    <Form.Label>Название</Form.Label>
                    <Form.Control
                        type="text"
                        name="name"
                        onChange={handleChange}
                        value={request.name ?? ''}
                        isInvalid={errors?.nameError != null}
                    />
                    <Form.Control.Feedback type="invalid">
                        {errors?.nameError}
                    </Form.Control.Feedback>
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-description">
                    <Form.Label>Описание лота</Form.Label>
                    <Form.Control
                        as="textarea"
                        rows={3}
                        type="text"
                        name="description"
                        onChange={handleChange}
                        value={request.description ?? ''}
                        isInvalid={errors?.descriptionError != null}
                    />
                    <Form.Control.Feedback type="invalid">
                        {errors?.descriptionError}
                    </Form.Control.Feedback>
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-category">
                    <Form.Label>Категория</Form.Label>
                    <Form.Select
                        name="categoryId"
                        value={request.categoryId ?? ''}
                        onChange={handleChange}
                        isInvalid={errors?.categoryIdError != null}
                    >
                        <option value="">Выберите категорию</option>
                        {categories.map(category => (
                            <option key={category.id} value={category.id}>
                                {category.name}
                            </option>
                        ))}
                    </Form.Select>
                    <Form.Control.Feedback type="invalid">
                        {errors?.categoryIdError}
                    </Form.Control.Feedback>
                    {categoriesError !== null && <Form.Text className="text-danger">{categoriesError}</Form.Text>}
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-start-price">
                    <Form.Label>Стартовая цена</Form.Label>
                    <Form.Control
                        type="number"
                        min={0}
                        step="0.01"
                        name="startPrice"
                        onChange={handleChange}
                        value={request.startPrice ?? ''}
                        isInvalid={errors?.startPriceError != null}
                    />
                    <Form.Control.Feedback type="invalid">
                        {errors?.startPriceError}
                    </Form.Control.Feedback>
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-buyout-price">
                    <Form.Label>Цена выкупа лота</Form.Label>
                    <Form.Control
                        type="number"
                        min={0}
                        step="0.01"
                        name="buyoutPrice"
                        onChange={handleChange}
                        value={request.buyoutPrice ?? ''}
                        isInvalid={errors?.buyoutError != null}
                    />
                    <Form.Control.Feedback type="invalid">
                        {errors?.buyoutError}
                    </Form.Control.Feedback>
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-min-step">
                    <Form.Label>Минимальный шаг ставки</Form.Label>
                    <Form.Control
                        type="number"
                        min={0}
                        step="0.01"
                        name="minStep"
                        onChange={handleChange}
                        value={request.minStep ?? ''}
                        isInvalid={errors?.minStepError != null}
                    />
                    <Form.Control.Feedback type="invalid">
                        {errors?.minStepError}
                    </Form.Control.Feedback>
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-end-at">
                    <Form.Label>Окончание торгов</Form.Label>
                    <DatePicker
                        selected={request.endAt}
                        onChange={(date: Date | null) =>
                            setRequest(prev => ({ ...prev, endAt: date }))
                        }
                        showTimeSelect
                        timeFormat="HH:mm"
                        timeIntervals={15}
                        dateFormat="dd.MM.yyyy HH:mm"
                        minDate={new Date()}
                        placeholderText="Выберите дату и время"
                        className={`form-control${errors?.endAtError != null ? ' is-invalid' : ''}`}
                        wrapperClassName="d-block w-100"
                    />
                    {errors?.endAtError != null && (
                        <div className="invalid-feedback d-block">{errors.endAtError}</div>
                    )}
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-cover">
                    <Form.Label>Обложка</Form.Label>
                    <Form.Control
                        type="file"
                        accept="image/jpeg,image/png,image/webp,.jpg,.jpeg,.png,.webp"
                        onChange={handleCoverChange}
                        isInvalid={errors?.coverError != null}
                    />
                    {cover !== null && <Form.Text className="d-block">{cover.name}</Form.Text>}
                    <Form.Control.Feedback type="invalid">
                        {errors?.coverError}
                    </Form.Control.Feedback>
                </Form.Group>
                <Form.Group className="mb-3" controlId="form-images">
                    <Form.Label>Остальные изображения</Form.Label>
                    <Form.Control
                        type="file"
                        multiple
                        accept="image/jpeg,image/png,image/webp,.jpg,.jpeg,.png,.webp"
                        onChange={handleImagesChange}
                        isInvalid={errors?.imagesError != null}
                    />
                    {images.length > 0 && (
                        <Form.Text className="d-block">
                            {images.map(image => image.name).join(', ')}
                        </Form.Text>
                    )}
                    <Form.Control.Feedback type="invalid">
                        {errors?.imagesError}
                    </Form.Control.Feedback>
                </Form.Group>
                <Button variant="outline-secondary" name="draft" type="submit">
                    Сохранить черновик
                </Button>{' '}
                <Button variant="primary" type="submit" name="publish">
                    Сохранить и опубликовать
                </Button>
                {submitError !== null && <Form.Text className="text-danger d-block mt-2">{submitError}</Form.Text>}
            </Form>
        </>
    )
}

function emptyLotErrors(imageErrors: { coverError: string | null; imagesError: string | null }): ValidateResult {
    return {
        nameError: null,
        descriptionError: null,
        categoryIdError: null,
        startPriceError: null,
        buyoutError: null,
        minStepError: null,
        endAtError: null,
        coverError: imageErrors.coverError,
        imagesError: imageErrors.imagesError,
    };
}

function mergeErrors(
    lotErrors: ValidateResult | null,
    imageErrors: { coverError: string | null; imagesError: string | null } | null,
): ValidateResult | null {
    if (lotErrors === null && imageErrors === null) {
        return null;
    }

    return {
        nameError: lotErrors?.nameError ?? null,
        descriptionError: lotErrors?.descriptionError ?? null,
        categoryIdError: lotErrors?.categoryIdError ?? null,
        startPriceError: lotErrors?.startPriceError ?? null,
        buyoutError: lotErrors?.buyoutError ?? null,
        minStepError: lotErrors?.minStepError ?? null,
        endAtError: lotErrors?.endAtError ?? null,
        coverError: imageErrors?.coverError ?? null,
        imagesError: imageErrors?.imagesError ?? null,
    };
}

function buildLotForm(request: LotProps, cover: File | null, images: File[]): FormData {
    const form = new FormData();
    if (request.name !== null) {
        form.append('name', request.name);
    }
    if (request.description !== null) {
        form.append('description', request.description);
    }
    if (request.categoryId !== null) {
        form.append('categoryId', request.categoryId);
    }
    if (request.startPrice !== null) {
        form.append('startPrice', String(request.startPrice));
    }
    if (request.buyoutPrice !== null) {
        form.append('buyoutPrice', String(request.buyoutPrice));
    }
    if (request.minStep !== null) {
        form.append('minStep', String(request.minStep));
    }
    if (request.endAt !== null) {
        form.append('endAt', request.endAt.toISOString());
    }
    if (cover !== null) {
        form.append('files', cover);
        for (const image of images) {
            form.append('files', image);
        }
        form.append('coverIndex', '0');
    }

    return form;
}

export default CreateLot;